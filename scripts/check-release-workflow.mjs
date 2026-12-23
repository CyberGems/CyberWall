// Release workflow hardening guard (SUITE-SECURITY.md section 6).
// Fails when the release workflow stops pinning actions by commit SHA, drops
// the build provenance attestation or the SBOM, publishes an SBOM it never
// generated, or when any workflow floats a reusable shared workflow on @main.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const workflowsDir = path.join(root, '.github', 'workflows');
const problems = [];

const release = fs.readFileSync(path.join(workflowsDir, 'release.yml'), 'utf8');
const releaseLines = release.split(/\r?\n/);

let pinnedUses = 0;
for (const line of releaseLines) {
  if (/^\s*#/.test(line)) continue;
  const match = /^\s*-?\s*uses:\s*(\S+)/.exec(line);
  if (!match) continue;
  const ref = match[1];
  if (ref.startsWith('./')) continue; // local composite actions ship with the checkout
  if (!/@[0-9a-f]{40}$/.test(ref)) {
    problems.push(`release.yml uses a mutable ref instead of a commit SHA: ${ref}`);
    continue;
  }
  pinnedUses += 1;
}
if (pinnedUses === 0) problems.push('release.yml has no SHA-pinned uses: lines to check');

if (!/uses:\s*actions\/attest-build-provenance@[0-9a-f]{40}\b/.test(release)) {
  problems.push('release.yml does not attest build provenance with actions/attest-build-provenance');
}
if (!/^\s*id-token:\s*write\s*$/m.test(release)) {
  problems.push('release.yml does not grant id-token: write for provenance');
}
if (!/^\s*attestations:\s*write\s*$/m.test(release)) {
  problems.push('release.yml does not grant attestations: write for provenance');
}
if (!/^\s*subject-path:\s*\|?\s*$/m.test(release)) {
  problems.push('the provenance step has no subject-path');
}

if (!/uses:\s*anchore\/sbom-action@[0-9a-f]{40}\b/.test(release)) {
  problems.push('release.yml does not generate an SBOM with anchore/sbom-action');
}
if (!/output-file:\s*\S*sbom\.spdx\.json/.test(release)) {
  problems.push('the SBOM step does not write sbom.spdx.json');
}
const sbomMentions = (release.match(/sbom\.spdx\.json/g) ?? []).length;
if (sbomMentions < 2) {
  problems.push('sbom.spdx.json is generated but never uploaded with the release');
}

for (const name of fs.readdirSync(workflowsDir).filter((entry) => /\.ya?ml$/.test(entry))) {
  const text = fs.readFileSync(path.join(workflowsDir, name), 'utf8');
  for (const line of text.split(/\r?\n/)) {
    if (/^\s*#/.test(line)) continue;
    const match = /^\s*-?\s*uses:\s*(\S+@main)\b/.exec(line);
    if (match) problems.push(`${name} floats a reusable workflow on @main: ${match[1]}`);
  }
}

if (problems.length > 0) {
  console.error('SMOKE FAIL release workflow hardening (SUITE-SECURITY.md section 6):');
  for (const problem of problems) console.error(`  - ${problem}`);
  process.exit(1);
}
console.log(
  `SMOKE PASS release workflow pins ${pinnedUses} action refs, attests provenance, publishes an SBOM and pins shared workflows`,
);
