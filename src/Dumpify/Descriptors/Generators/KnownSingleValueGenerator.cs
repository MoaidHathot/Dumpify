using Dumpify.Descriptors.ValueProviders;
using Spectre.Console.Rendering;
using System.Numerics;

namespace Dumpify.Descriptors.Generators;

internal class KnownSingleValueGenerator : IDescriptorGenerator
{
    private static readonly HashSet<RuntimeTypeHandle> _singleValueTypes = new()
    {
        typeof(bool).TypeHandle,
        typeof(byte).TypeHandle,
        typeof(sbyte).TypeHandle,
        typeof(short).TypeHandle,
        typeof(ushort).TypeHandle,
        typeof(int).TypeHandle,
        typeof(uint).TypeHandle,
        typeof(long).TypeHandle,
        typeof(ulong).TypeHandle,
#if NET7_0_OR_GREATER
        typeof(Int128).TypeHandle,
        typeof(UInt128).TypeHandle,
#endif
        typeof(BigInteger).TypeHandle,
        typeof(float).TypeHandle,
        typeof(double).TypeHandle,
        typeof(decimal).TypeHandle,
        typeof(string).TypeHandle,
        typeof(char).TypeHandle,
        typeof(nuint).TypeHandle,
        typeof(nint).TypeHandle,
#if NET5_0_OR_GREATER
        typeof(Half).TypeHandle,
#endif
    };

#if !NET7_0_OR_GREATER
    static KnownSingleValueGenerator()
    {
        // .NET 7–9 apps use the net6.0 build, which cannot reference these types at compile time.
        AddCoreTypeIfAvailable("System.Int128");
        AddCoreTypeIfAvailable("System.UInt128");
    }

    private static void AddCoreTypeIfAvailable(string fullName)
    {
        if (typeof(object).Assembly.GetType(fullName) is Type type)
        {
            _singleValueTypes.Add(type.TypeHandle);
        }
    }
#endif

    public IDescriptor? Generate(Type type, IValueProvider? valueProvider, IMemberProvider memberProvider)
    {
        if (type.IsEnum || _singleValueTypes.Contains(type.TypeHandle) || typeof(IRenderable).IsAssignableFrom(type))
        {
            return new SingleValueDescriptor(type, valueProvider);
        }

        return null;
    }
}
