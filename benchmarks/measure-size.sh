#!/usr/bin/env bash
# Prints the size of the same program, compiled to WebAssembly with NetWasm (https://github.com/zion-sati/NetWasm), with
# System.Text.Json's source generator, with Odinson, and without JSON. It reads and writes each of 10 or 30 record types.
# The types differ as those of an application do: 3 to 12 members, 7.5 on average, with different names, types and order.
# Were they alike, the compiler would make one function of many. Runs the programs if wasmtime is there.
set -euo pipefail
repository="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

# Names, C# type and JSON value. A hash sign stands for a number that differs from type to type.
members=(
  'Id Quantity Level Stock Rank|int|#' 'Name Title City Label Owner|string|"Text #"' 'Active Visible Paid Locked Shared|bool|true'
  'Price Weight Width Score Ratio|double|#.25' 'Kind State Mode Priority Stage|Kind|1' 'At Origin Target Center Corner|Place|{"X":#,"Y":-7}'
  'Size Views Offset Serial Version|long|#000000000000' 'Note Comment Hint Alias Reason|string?|null'
  'Created Updated Due Opened Closed|DateTime|"2026-01-02T03:04:05"' 'Tags Roles Lines Groups Links|List<string>|["a","b#"]'
  'Total Tax Discount Balance Fee|decimal|#.10' 'Key Session Batch Device Token|Guid|"6f9619ff-8b86-d011-b42d-00cf4fc964ff"'
)

# The members of a type, for "json" or "parameters".
members_of() { # type form
  local steps=(1 5 7 11) result='' count=$(($1 * 7 % 10 + 3)) k names kind value
  for ((k = 0; k < count; k++)); do
    IFS='|' read -r names kind value <<< "${members[$((($1 + k * ${steps[$1 % 4]}) % 12))]}"
    read -r -a names <<< "$names"
    local name="${names[$((($1 + k) % 5))]}"
    case "$2" in
      json) result+=",\"$name\":${value//#/$(($1 + 1))}" ;;
      parameters) result+=", $kind $name" ;;
    esac
  done
  result="${result#,}"
  printf '%s' "${result# }"
}

write_program() { # library types
  local library="$1" types="$2" i
  echo 'using System.Text.Json; using System.Text.Json.Serialization;'
  echo 'long total = 0;'
  for ((i = 0; i < types; i++)); do
    echo "byte[] json$i = \"\"\"{$(members_of $i json)}\"\"\"u8.ToArray();"
    case "$library" in
      SystemTextJson) echo "total += JsonSerializer.SerializeToUtf8Bytes(JsonSerializer.Deserialize(json$i, Context.Default.Item$i)!, Context.Default.Item$i).Length;" ;;
      Odinson) echo "total += Item$i.FromJson(json$i)!.ToJsonUtf8Bytes().Length;" ;;
      None) echo "total += json$i.Length;" ;;
    esac
  done
  echo 'Console.WriteLine(total);'
  local attribute=''
  if [[ "$library" == Odinson ]]; then attribute='[Json] '; fi
  echo 'public enum Kind { First, Second, Third }'
  echo "${attribute}public partial record Place(int X, int Y);"
  for ((i = 0; i < types; i++)); do
    echo "${attribute}public partial record Item$i($(members_of $i parameters));"
  done
  if [[ "$library" == SystemTextJson ]]; then
    for ((i = 0; i < types; i++)); do echo "[JsonSerializable(typeof(Item$i))]"; done
    echo 'internal sealed partial class Context : JsonSerializerContext;'
  fi
}

write_project() {
  cat << PROJECT
<Project Sdk="NetWasm.Sdk/0.18.1">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0-netwasm</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
  <ItemGroup>
    <Using Include="Odinson.JsonAttribute" Alias="JsonAttribute" />
    <ProjectReference Include="$repository/src/Odinson/Odinson.csproj" />
    <ProjectReference Include="$repository/src/Odinson.Generator/Odinson.Generator.csproj" OutputItemType="Analyzer" ReferenceOutputAssembly="false" />
  </ItemGroup>
</Project>
PROJECT
}

for level in ${LEVELS:-O3 Oz}; do
  for types in 10 30; do
    for library in None SystemTextJson Odinson; do
      folder="$work/$library$types$level"
      mkdir "$folder"
      write_program "$library" "$types" > "$folder/Program.cs"
      write_project > "$folder/Size.csproj"
      dotnet publish "$folder/Size.csproj" -c Release -o "$folder/program" -v q -nologo -p:NetWasmOptimization="$level" >&2
      program="$folder/program/Size.wasm"
      printed=''
      if command -v wasmtime > /dev/null; then printed=", prints $(wasmtime run -Sp3 "$program" 2> "$work/messages" || cat "$work/messages")"; fi
      brotli=$(node -e 'const z=require("zlib"),b=require("fs").readFileSync(process.argv[1]);console.log(z.brotliCompressSync(b,{params:{[z.constants.BROTLI_PARAM_QUALITY]:11,[z.constants.BROTLI_PARAM_LGWIN]:24,[z.constants.BROTLI_PARAM_SIZE_HINT]:b.length}}).length)' "$program")
      printf '%s, %2d types, %-14s %9d bytes, %8d with Brotli 11%s\n' "$level" "$types" "$library" "$(wc -c < "$program")" "$brotli" "$printed"
    done
  done
done
