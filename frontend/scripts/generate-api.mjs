// Writes the app's types, input checks and API version from the server's description, so they can't drift apart.
import { createClient } from '@hey-api/openapi-ts';
import { readFile, writeFile } from 'node:fs/promises';

const input = '../backend/api.json';
const output = 'src/server/api';

await createClient({ input, output: { path: output, clean: true }, plugins: ['@hey-api/typescript', { name: 'zod', compatibilityVersion: 'mini' }], logs: { level: 'warn' } });

const { info } = JSON.parse(await readFile(input, 'utf8'));
await writeFile(`${output}/version.gen.ts`, `// This file is auto-generated from the server\n\nexport const apiVersion = ${Number(info.version)};\n`);
