using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

namespace HandsOnFishing.Tests
{
    /// <summary>
    /// Reads RimWorld's compiled code (Assembly-CSharp.dll) without loading or running it: the
    /// fields of a type, and for each method the methods it calls (in order), the strings it uses,
    /// and its float constants.
    /// </summary>
    internal sealed class GameCode : IDisposable
    {
        private static readonly Lazy<GameCode> Shared = new(() => new GameCode(GameInstall.GameAssembly));
        private static readonly Dictionary<short, OpCode> OpCodesByValue = typeof(OpCodes)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(f => (OpCode)f.GetValue(null))
            .ToDictionary(op => op.Value);

        private readonly PEReader pe;
        private readonly MetadataReader md;

        public static GameCode Instance => Shared.Value;

        private GameCode(string path)
        {
            pe = new PEReader(File.OpenRead(path));
            md = pe.GetMetadataReader();
        }

        public void Dispose() => pe.Dispose();

        public sealed record Method(string Name, List<string> Calls, List<string> Strings, List<float> FloatConstants);

        public IEnumerable<string> FieldNames(string typeFullName)
        {
            var type = md.GetTypeDefinition(FindType(typeFullName));
            return type.GetFields().Select(h => md.GetString(md.GetFieldDefinition(h).Name));
        }

        /// <summary>Strings used by the methods of a type with this name (all overloads).</summary>
        public List<string> StringsIn(string typeFullName, string methodName)
        {
            var type = md.GetTypeDefinition(FindType(typeFullName));
            return type.GetMethods()
                .Where(h => md.GetString(md.GetMethodDefinition(h).Name) == methodName)
                .SelectMany(h => Read(h).Strings)
                .ToList();
        }

        /// <summary>Every method of a type and of the types nested in it (lambdas, iterators).</summary>
        public List<Method> MethodsInTypeAndNested(string typeFullName)
        {
            var root = FindType(typeFullName);
            return md.TypeDefinitions
                .Where(t => IsSameOrNestedIn(t, root))
                .SelectMany(t => md.GetTypeDefinition(t).GetMethods())
                .Select(Read)
                .ToList();
        }

        public HashSet<string> CallsInTypeAndNested(string typeFullName)
        {
            return MethodsInTypeAndNested(typeFullName).SelectMany(m => m.Calls).ToHashSet();
        }

        private TypeDefinitionHandle FindType(string fullName)
        {
            foreach (var handle in md.TypeDefinitions)
            {
                var type = md.GetTypeDefinition(handle);
                if (type.GetDeclaringType().IsNil && $"{md.GetString(type.Namespace)}.{md.GetString(type.Name)}" == fullName)
                {
                    return handle;
                }
            }
            throw new InvalidOperationException($"The game no longer has a type named {fullName}.");
        }

        private bool IsSameOrNestedIn(TypeDefinitionHandle type, TypeDefinitionHandle root)
        {
            for (var t = type; !t.IsNil; t = md.GetTypeDefinition(t).GetDeclaringType())
            {
                if (t == root)
                {
                    return true;
                }
            }
            return false;
        }

        private Method Read(MethodDefinitionHandle handle)
        {
            var def = md.GetMethodDefinition(handle);
            var result = new Method(md.GetString(def.Name), new List<string>(), new List<string>(), new List<float>());
            if (def.RelativeVirtualAddress == 0)
            {
                return result;
            }

            byte[] il = pe.GetMethodBody(def.RelativeVirtualAddress).GetILBytes();
            int i = 0;
            while (i < il.Length)
            {
                short value = il[i] == 0xFE ? (short)(0xFE00 | il[i + 1]) : il[i];
                i += il[i] == 0xFE ? 2 : 1;
                OpCode op = OpCodesByValue[value];
                switch (op.OperandType)
                {
                    case OperandType.InlineMethod:
                        result.Calls.Add(MethodName(MetadataTokens.EntityHandle(BitConverter.ToInt32(il, i))));
                        break;
                    case OperandType.InlineString:
                        result.Strings.Add(md.GetUserString(MetadataTokens.UserStringHandle(BitConverter.ToInt32(il, i) & 0xFFFFFF)));
                        break;
                    case OperandType.ShortInlineR:
                        result.FloatConstants.Add(BitConverter.ToSingle(il, i));
                        break;
                }
                i += OperandSize(op.OperandType, il, i);
            }
            return result;
        }

        private static int OperandSize(OperandType type, byte[] il, int at)
        {
            switch (type)
            {
                case OperandType.InlineNone: return 0;
                case OperandType.ShortInlineBrTarget:
                case OperandType.ShortInlineI:
                case OperandType.ShortInlineVar: return 1;
                case OperandType.InlineVar: return 2;
                case OperandType.InlineI8:
                case OperandType.InlineR: return 8;
                case OperandType.InlineSwitch: return 4 + 4 * BitConverter.ToInt32(il, at);
                default: return 4;
            }
        }

        /// <summary>"DeclaringType::Name", without namespaces, for a called method.</summary>
        private string MethodName(EntityHandle handle)
        {
            switch (handle.Kind)
            {
                case HandleKind.MethodDefinition:
                    {
                        var def = md.GetMethodDefinition((MethodDefinitionHandle)handle);
                        return $"{md.GetString(md.GetTypeDefinition(def.GetDeclaringType()).Name)}::{md.GetString(def.Name)}";
                    }
                case HandleKind.MemberReference:
                    {
                        var member = md.GetMemberReference((MemberReferenceHandle)handle);
                        return $"{TypeName(member.Parent)}::{md.GetString(member.Name)}";
                    }
                case HandleKind.MethodSpecification:
                    return MethodName(md.GetMethodSpecification((MethodSpecificationHandle)handle).Method);
                default:
                    return "?";
            }
        }

        private string TypeName(EntityHandle handle)
        {
            switch (handle.Kind)
            {
                case HandleKind.TypeReference:
                    return md.GetString(md.GetTypeReference((TypeReferenceHandle)handle).Name);
                case HandleKind.TypeDefinition:
                    return md.GetString(md.GetTypeDefinition((TypeDefinitionHandle)handle).Name);
                case HandleKind.TypeSpecification:
                    // A generic type, such as List<Thing>. Its name isn't needed here.
                    return "?";
                default:
                    return "?";
            }
        }
    }
}
