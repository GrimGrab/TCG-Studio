// Builds the mod's drawing of the hit moments for the browser (../moments, C#) into public/moments, so the page always runs the
// code the mod is built from. Runs before every dev and build; skipped while nothing changed.
import { execFileSync } from 'node:child_process';
import { cpSync, existsSync, mkdtempSync, readdirSync, rmSync, statSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const project = join(here, '../../moments');
const sources = [project, join(here, '../../../src/TCGCustomCards/Runtime/HitMoments/Drawing')];
const out = join(here, '../public/moments');

const newest = Math.max(...sources.flatMap((d) => [d, ...readdirSync(d).filter((f) => /\.(cs|csproj)$/.test(f)).map((f) => join(d, f))]).map((f) => statSync(f).mtimeMs));
const built = join(out, 'dotnet.js');
if (!existsSync(built) || statSync(built).mtimeMs < newest) {
  const to = mkdtempSync(join(tmpdir(), 'moments-'));
  try {
    execFileSync('dotnet', ['publish', join(project, 'Moments.csproj'), '-c', 'Release', '-v', 'q', '-nologo', '-o', to], { stdio: 'inherit' });
    rmSync(out, { recursive: true, force: true });
    cpSync(join(to, 'wwwroot/_framework'), out, { recursive: true });
  } finally { rmSync(to, { recursive: true, force: true }); }
}
