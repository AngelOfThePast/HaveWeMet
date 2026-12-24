using System.Reflection;
using System.Reflection.Emit;
using Dalamud.Game.ClientState.Objects.SubKinds;

namespace ProcessingTests;

// Your character standing in the world. Every member answers with nothing, since a proxy can't hand out the spans some of them return.
public static class FakeCharacter
{
    #region Actions

    public static IPlayerCharacter Create()
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("FakeCharacter"), AssemblyBuilderAccess.Run);
        var type = assembly.DefineDynamicModule("FakeCharacter").DefineType("Character", TypeAttributes.Public, typeof(object), [typeof(IPlayerCharacter)]);
        var asked = typeof(IPlayerCharacter).GetInterfaces().Append(typeof(IPlayerCharacter))
                                                            .SelectMany(i => i.GetMethods())
                                                            .Where(m => m.IsAbstract);
        foreach (var member in asked)
        {
            AnswerWithNothing(type, member);
        }

        return (IPlayerCharacter)Activator.CreateInstance(type.CreateType())!;
    }

    private static void AnswerWithNothing(TypeBuilder type, MethodInfo member)
    {
        var parameters = member.GetParameters().Select(p => p.ParameterType).ToArray();
        var answer = type.DefineMethod($"{member.DeclaringType!.Name}.{member.Name}", MethodAttributes.Private | MethodAttributes.Virtual | MethodAttributes.Final | MethodAttributes.NewSlot, member.ReturnType, parameters);
        var code = answer.GetILGenerator();
        if (member.ReturnType != typeof(void))
        {
            var nothing = code.DeclareLocal(member.ReturnType);
            code.Emit(OpCodes.Ldloca, nothing);
            code.Emit(OpCodes.Initobj, member.ReturnType);
            code.Emit(OpCodes.Ldloc, nothing);
        }

        code.Emit(OpCodes.Ret);
        type.DefineMethodOverride(answer, member);
    }

    #endregion
}
