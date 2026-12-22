#!/bin/bash
# Doba ruchu bez Unity. UNITY = .../Editor/Data (dotnet i csc z edytora). Wynik 0 = bez nachodzenia i bez zatoru.
D=${UNITY:?}; T=$(cd "$(dirname "$0")" && pwd); O=$(mktemp -d); A=$T/../../../../unity-city/Assets/Windows/Zycie/BraxUlice.cs
python3 "$T/miejsca.py" > $O/miejsca.txt; export DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1
R=$(for f in $D/NetStandard/ref/2.1.0/*.dll; do echo -n " -r:$f"; done)
$D/NetCoreRuntime/dotnet $D/DotNetSdkRoslyn/csc.dll -nologo -nostdlib+ -noconfig -optimize+ -langversion:9.0 -nowarn:1701,1702,0649 -define:BRAX_WINDOWS -out:$O/test.dll $R -r:$D/Managed/UnityEngine/UnityEngine.CoreModule.dll "$T/Test.cs" "$A" || exit 2
cp $D/Managed/UnityEngine/UnityEngine.CoreModule.dll $D/Managed/UnityEngine/UnityEngine.SharedInternalsModule.dll $O/; V=$(ls $D/NetCoreRuntime/shared/Microsoft.NETCore.App | tail -1)
echo "{\"runtimeOptions\":{\"tfm\":\"net6.0\",\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"$V\"}}}" > $O/test.runtimeconfig.json
$D/NetCoreRuntime/dotnet $O/test.dll "${1:-26}" "${2:-1.5}" $O/miejsca.txt; W=$?; rm -rf $O; exit $W
