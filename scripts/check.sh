#!/usr/bin/env bash
set -euo pipefail
# Drop host MSBuild, NuGet, profiler and startup-hook settings before any SDK call.
if [[ $# == 1 ]]; then
  exec env -i PATH=/usr/bin:/bin /bin/bash "$0" --isolated "$1"
fi
[[ $# == 2 && $1 == --isolated ]]
shift
archive=$(realpath "${1:?provide .NET SDK archive}")
src=$(cd "$(dirname "$0")" && pwd)
work=$(mktemp -d)
trap 'rm -rf -- "$work"' EXIT
cd "$work"
export HOME="$work" DOTNET_CLI_HOME="$work" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_CLI_UI_LANGUAGE=en-US
sdk="$work/sdk"
mkdir "$sdk" empty
cp "$archive" sdk.tar.gz
echo "04194d97c08e371b9a91fa0617ad23dc6b228d3f7c776201c01af1433d569f95f3f30c88c6617c3bbc70f54eb8b4c4333a8b02bdb3ec80fb684dce54e2a37da5  sdk.tar.gz" | sha512sum --check
tar -xzf sdk.tar.gz -C "$sdk"
(cd "$sdk" && sha256sum -c <<'HASHES'
cfc21f5e8bd655ae997eec916138b707b1d290b83272c02a95c9f821b8c87310  LICENSE.txt
a23b002c46aefb09cc66525318ccb6db0023f1cee96c35918a13bdb0242b6896  ThirdPartyNotices.txt
HASHES
)
export DOTNET_ROOT="$sdk" NUGET_PACKAGES="$work/cache" DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=1
# Exercise both formats against an empty source before the independent probes.
(
  cd "$src/.."
  printf '<configuration><packageSources><clear/></packageSources></configuration>' > "$work/offline.config"
  for solution in Azesp.Forge.sln Azesp.Forge.slnx; do
    "$sdk/dotnet" restore "$solution" -m:1 --configfile "$work/offline.config"
    for configuration in Debug Release; do
      "$sdk/dotnet" build "$solution" -m:1 -c "$configuration" --no-incremental --no-restore
      "$sdk/dotnet" test "$solution" -m:1 -c "$configuration" --no-build --no-restore | tee "$work/assertions.log"
      grep -Fq 'Passed Azesp.Forge.Smoke assertions' "$work/assertions.log"
    done
  done
)
