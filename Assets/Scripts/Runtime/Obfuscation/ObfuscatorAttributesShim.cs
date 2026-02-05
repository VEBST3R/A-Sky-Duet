// This shim defines Beebyte Obfuscator attributes when the obfuscator package is not present.
// To avoid type redefinition conflicts when you import Beebyte Obfuscator,
// add the scripting define symbol USE_BEEBYTE_OBFUSCATOR in Project Settings > Player,
// which will disable this shim and use the real attributes from the package.

#if !USE_BEEBYTE_OBFUSCATOR
namespace Beebyte.Obfuscator
{
    [System.AttributeUsage(System.AttributeTargets.All, Inherited = false)]
    public sealed class DoNotObfuscate : System.Attribute { }

    [System.AttributeUsage(System.AttributeTargets.All, Inherited = false)]
    public sealed class SkipRename : System.Attribute { }
}
#endif
