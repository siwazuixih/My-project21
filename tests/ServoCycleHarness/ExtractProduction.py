"""Compile exact production wait/identity/failure logic against an in-memory transport."""
from pathlib import Path
import sys
s=Path(sys.argv[1]).read_text()
def section(start,end):
    return s[s.index(start):s.index(end,s.index(start))]
parts=[section('    [Serializable]\n    private sealed class BridgeStatus','    private AssemblyConfirmation assemblyConfirmation;'),
       section('    public sealed class CommandResult','    [RuntimeInitializeOnLoadMethod'),
       section('    public string LastCycleFirstError','    private async Task CaptureContactEvidenceAsync')]
Path(sys.argv[2]).write_text('using System;\nusing System.IO;\nusing System.Threading;\nusing System.Threading.Tasks;\nusing UnityEngine;\npublic partial class ServoCycleUnderTest\n{\n'+'\n'.join(parts)+'\n}\n')
