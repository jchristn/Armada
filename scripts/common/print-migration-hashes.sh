#!/usr/bin/env bash
# =====================================================================
# print-migration-hashes.sh -- print the SHA-256 of each schema migration of
# this checkout, per provider, in the form of
# src/Test.Shared/Suites/Database/ShippedMigrationHashes.cs.
#
# Run it on a checkout of a release tag, after the tag is pushed, and paste
# the two lists into ShippedMigrationHashes.cs (Sqlite, then Postgresql). Then
# raise LastShippedVersion to the last version printed. The hashed text is
# the text of SchemaSourceSuite.Canonical, which Database.SchemaSource checks;
# the script holds its own copy, so compare a run with --after 0 first.
#
# Usage:
#   print-migration-hashes.sh [--after <version>] [--framework net10.0]
#
# --after prints only the migrations above that version (default: the
# LastShippedVersion of the checkout, so a run prints what the release adds).
# --after 0 prints every migration, which lets you compare the shipped ones.
# Starts no Admiral and touches no database.
# =====================================================================
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/../.." && pwd)"
usage() { awk 'NR == 1 { next } /^#/ { sub(/^# ?/, ""); print; next } { exit }' "${BASH_SOURCE[0]}"; }
case "${1:-}" in -h|--help) usage; exit 0 ;; esac
command -v dotnet >/dev/null 2>&1 || { echo "ERROR: dotnet was not found on PATH" >&2; exit 1; }

AFTER=""
FRAMEWORK="net10.0"
while [ $# -gt 0 ]; do
    case "$1" in
        --after) AFTER="${2:?--after needs a version}"; shift 2 ;;
        --framework|-f) FRAMEWORK="${2:?--framework needs a value}"; shift 2 ;;
        *) echo "ERROR: unknown argument $1 (run with -h for usage)" >&2; exit 2 ;;
    esac
done

if [ -z "$AFTER" ]; then
    AFTER="$(sed -n 's/.*LastShippedVersion = \([0-9][0-9]*\);.*/\1/p' "$REPO_ROOT/src/Test.Shared/Suites/Database/ShippedMigrationHashes.cs")"
fi

# The real path: /var is a link on macOS, and a relative project path from the linked folder points nowhere.
WORK="$(cd "$(mktemp -d)" && pwd -P)"
trap 'rm -rf "$WORK"' EXIT
cat > "$WORK/hashes.cs" <<EOF
#:project $REPO_ROOT/src/Armada.Core/Armada.Core.csproj
#:property TargetFramework=$FRAMEWORK
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Globalization;
using Armada.Core.Database;

int after = int.Parse(args[0]);
Print("Sqlite", Armada.Core.Database.Sqlite.Queries.TableQueries.GetMigrations(), after);
Print("Postgresql", Armada.Core.Database.Postgresql.Queries.TableQueries.GetMigrations(), after);

static void Print(string provider, List<SchemaMigration> migrations, int after)
{
    Console.WriteLine("// " + provider);
    foreach (SchemaMigration migration in migrations)
    {
        if (migration.Version <= after) continue;
        string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Canonical(migration)))).ToLowerInvariant();
        Console.WriteLine("            { " + migration.Version + ", \"" + hash + "\" },");
    }
}

// The same text as SchemaSourceSuite.Canonical. A run with --after 0 must give the hashes already in ShippedMigrationHashes.cs.
static string Canonical(SchemaMigration migration)
{
    StringBuilder sb = new StringBuilder();
    sb.Append("=== VERSION ").Append(migration.Version.ToString(CultureInfo.InvariantCulture)).Append('\n');
    sb.Append("DESC: ").Append(migration.Description).Append('\n');
    foreach (string statement in migration.Statements) sb.Append("--- STMT\n").Append(statement).Append('\n');
    sb.Append("--- CHECK\n").Append(migration.AlreadyAppliedCheckSql ?? "<null>").Append('\n');
    return sb.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);
}
EOF
dotnet build "$WORK/hashes.cs" > "$WORK/build.log" 2>&1 || { cat "$WORK/build.log" >&2; exit 1; }
dotnet run --no-build "$WORK/hashes.cs" -- "$AFTER"
