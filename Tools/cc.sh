#!/bin/bash
# CoreCheck with no NuGet: runs a private copy that uses the SDK's own Newtonsoft.Json. Prints the count and what failed; the full output's path is last.
root="$(cd "$(dirname "$0")/.." && pwd)"
json="$(find /usr/lib/dotnet /usr/share/dotnet /root/.dotnet -name Newtonsoft.Json.dll -path '*sdk*' 2>/dev/null | head -1)"
[ -n "$json" ] || { echo "no .NET SDK found: apt-get install -y dotnet-sdk-8.0" >&2; exit 1; }
copy="$(mktemp -d "$root/Tools/CoreCheckTmp.XXXXXX")"; out="$(mktemp /tmp/corecheck.XXXXXX)"
trap 'rm -rf "$copy"' EXIT
cp -r "$root/Tools/CoreCheck/." "$copy/"; rm -rf "$copy/bin" "$copy/obj"
sed -i -E "s#<PackageReference Include=\"Newtonsoft.Json\"[^>]*/>#<Reference Include=\"Newtonsoft.Json\"><HintPath>$json</HintPath></Reference>#" "$copy"/CoreCheck.csproj
echo '<configuration><packageSources><clear/></packageSources></configuration>' > "$copy/nuget.config"
(cd "$copy" && dotnet run) > "$out" 2>&1; code=$?
echo "exit $code, passed $(grep -c '^PASS' "$out")"
grep -vE '^PASS' "$out" | grep -E '^FAIL|error' | sort -u | head -20
echo "all of it: $out"; exit $code
