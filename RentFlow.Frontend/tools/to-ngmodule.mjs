#!/usr/bin/env node
// Converts standalone Angular components, directives and pipes to ones that are declared in an NgModule:
//   - "standalone: true" becomes "standalone: false" (added when the property is missing)
//   - the "imports: [...]" property is removed (a module provides these to its declarations)
//   - TypeScript imports that are no longer used are removed
//
// Usage (from the project root):
//   node tools/to-ngmodule.mjs            -> dry run: only prints what would change
//   node tools/to-ngmodule.mjs --write    -> changes the files and writes tools/ngmodule-report.json
//   node tools/to-ngmodule.mjs src/app --write
import { readdirSync, readFileSync, statSync, writeFileSync } from 'node:fs';
import { join, relative } from 'node:path';

const args = process.argv.slice(2);
const write = args.includes('--write');
const root = args.find((a) => !a.startsWith('--')) ?? 'src/app';
const DECORATORS = ['@Component', '@Directive', '@Pipe'];

function walk(dir, out = []) {
  for (const name of readdirSync(dir)) {
    const full = join(dir, name);
    if (statSync(full).isDirectory()) {
      if (name !== 'node_modules') walk(full, out);
    } else if (name.endsWith('.ts') && !name.endsWith('.spec.ts') && !name.endsWith('.d.ts')) {
      out.push(full);
    }
  }
  return out;
}

/** Index just after the string, template literal or comment that starts at i; i itself when none starts there. */
function skipLiteral(src, i) {
  const c = src[i];
  if (c === '"' || c === "'" || c === '`') {
    for (let j = i + 1; j < src.length; j++) {
      if (src[j] === '\\') {
        j++;
        continue;
      }
      if (src[j] === c) return j + 1;
    }
    return src.length;
  }
  if (c === '/' && src[i + 1] === '/') {
    const nl = src.indexOf('\n', i);
    return nl === -1 ? src.length : nl;
  }
  if (c === '/' && src[i + 1] === '*') {
    const end = src.indexOf('*/', i + 2);
    return end === -1 ? src.length : end + 2;
  }
  return i;
}

/** Index of the bracket that closes the one at "open" (strings and comments are skipped). */
function findClosing(src, open) {
  const pairs = { '(': ')', '[': ']', '{': '}' };
  const stack = [];
  for (let i = open; i < src.length; ) {
    const skipped = skipLiteral(src, i);
    if (skipped !== i) {
      i = skipped;
      continue;
    }
    const c = src[i];
    if (pairs[c]) stack.push(pairs[c]);
    else if (c === ')' || c === ']' || c === '}') {
      if (stack.pop() !== c) throw new Error('unbalanced brackets');
      if (stack.length === 0) return i;
    }
    i++;
  }
  throw new Error('missing closing bracket');
}

/** Finds the decorators that really are code (not mentioned in a comment or a string). */
function findDecorators(src) {
  const found = [];
  for (let i = 0; i < src.length; ) {
    const skipped = skipLiteral(src, i);
    if (skipped !== i) {
      i = skipped;
      continue;
    }
    const name = DECORATORS.find((d) => src.startsWith(d, i));
    if (name) {
      let p = i + name.length;
      while (/\s/.test(src[p])) p++;
      if (src[p] === '(') {
        const close = findClosing(src, p);
        found.push({ name, open: p, close });
        i = close + 1;
        continue;
      }
    }
    i++;
  }
  return found;
}

/** The top-level properties of the object literal between objOpen and objClose, as [start, end) text ranges. */
function topLevelProperties(src, objOpen, objClose) {
  const segments = [];
  let depth = 0;
  let segStart = objOpen + 1;

  for (let i = objOpen + 1; i < objClose; ) {
    const skipped = skipLiteral(src, i);
    if (skipped !== i) {
      i = skipped;
      continue;
    }
    const c = src[i];
    if (c === '(' || c === '[' || c === '{') depth++;
    else if (c === ')' || c === ']' || c === '}') depth--;
    else if (c === ',' && depth === 0) {
      segments.push([segStart, i + 1]);
      segStart = i + 1;
    }
    i++;
  }
  if (src.slice(segStart, objClose).trim()) segments.push([segStart, objClose]);

  const nameRe = /^\s*(?:(?:\/\/[^\n]*\n|\/\*[\s\S]*?\*\/)\s*)*([A-Za-z_$][\w$]*)\s*:/;
  return segments.map(([start, end]) => ({ start, end, name: nameRe.exec(src.slice(start, end))?.[1] ?? null }));
}

function convertFile(src) {
  const decorators = findDecorators(src);
  const changes = [];
  const removedIds = new Set();
  let out = src;

  // from the last decorator to the first, so earlier positions stay valid
  for (const dec of decorators.reverse()) {
    const objOpen = out.indexOf('{', dec.open);
    if (objOpen === -1 || objOpen > dec.close) continue; // @Component(someConfig): leave it and report it
    const objClose = findClosing(out, objOpen);
    const props = topLevelProperties(out, objOpen, objClose);

    const className = /^\s*(?:export\s+)?(?:default\s+)?(?:abstract\s+)?class\s+([A-Za-z_$][\w$]*)/.exec(
      out.slice(dec.close + 1),
    )?.[1];

    const standalone = props.find((p) => p.name === 'standalone');
    const imports = props.find((p) => p.name === 'imports');
    const wasStandalone = !standalone || /standalone\s*:\s*true/.test(out.slice(standalone.start, standalone.end));

    let text = out;
    let removed = [];

    // imports first (it can come after standalone, so removing it does not move the earlier property)
    if (imports) {
      const importsText = out.slice(imports.start, imports.end);
      const arrayText = importsText
        .slice(importsText.indexOf(':') + 1)
        .replace(/\/\*[\s\S]*?\*\//g, '')
        .replace(/\/\/[^\n]*/g, '');
      removed = [...arrayText.matchAll(/[A-Za-z_$][\w$]*/g)].map((m) => m[0]);
      text = text.slice(0, imports.start) + text.slice(imports.end);
    }

    // then standalone (recomputed on the new text)
    const newClose = findClosing(text, objOpen);
    const newProps = topLevelProperties(text, objOpen, newClose);
    const sa = newProps.find((p) => p.name === 'standalone');
    if (sa) {
      const segment = text.slice(sa.start, sa.end).replace(/(\bstandalone\s*:\s*)(true|false)/, '$1false');
      text = text.slice(0, sa.start) + segment + text.slice(sa.end);
    } else {
      const first = newProps[0];
      const indent = first ? (/^\s*/.exec(text.slice(first.start, first.end))?.[0] ?? '\n  ') : '\n  ';
      text = text.slice(0, objOpen + 1) + `${indent}standalone: false,` + text.slice(objOpen + 1);
    }

    if (text !== out) {
      out = text;
      removed.forEach((id) => removedIds.add(id));
      changes.push({ decorator: dec.name, className: className ?? '(unknown)', wasStandalone, removedImports: removed });
    }
  }

  return { out, changes, removedIds };
}

/** Removes the TypeScript imports of the given names when nothing else in the file uses them any more. */
function removeUnusedImports(src, ids) {
  const importRe = /import\s+(?:type\s+)?\{([^}]*)\}\s*from\s*(['"][^'"]+['"])\s*;?[ \t]*\r?\n?/g;
  const withoutImports = src.replace(importRe, '');
  const unused = new Set([...ids].filter((id) => !new RegExp(`(?<![\\w$])${id.replace(/\$/g, '\\$')}(?![\\w$])`).test(withoutImports)));
  if (!unused.size) return src;

  return src.replace(importRe, (whole, specifiers, from) => {
    const kept = specifiers
      .split(',')
      .map((s) => s.trim())
      .filter(Boolean)
      .filter((s) => {
        const local = s.replace(/^type\s+/, '').split(/\s+as\s+/).pop().trim();
        return !unused.has(local);
      });
    if (kept.length === specifiers.split(',').map((s) => s.trim()).filter(Boolean).length) return whole;
    return kept.length ? `import { ${kept.join(', ')} } from ${from};\n` : '';
  });
}

const report = [];
let filesChanged = 0;

for (const file of walk(root)) {
  const src = readFileSync(file, 'utf8');
  if (!DECORATORS.some((d) => src.includes(d))) continue;

  let result;
  try {
    result = convertFile(src);
  } catch (e) {
    console.error(`SKIPPED ${file}: ${e.message}`);
    continue;
  }
  if (!result.changes.length) continue;

  const finalSrc = removeUnusedImports(result.out, result.removedIds);
  filesChanged++;
  if (write) writeFileSync(file, finalSrc);

  for (const c of result.changes) {
    report.push({ file: relative('.', file).replaceAll('\\', '/'), ...c });
    console.log(
      `${write ? 'CHANGED' : 'WOULD CHANGE'} ${relative('.', file)}  ${c.className}` +
        (c.removedImports.length ? `  (imports removed: ${c.removedImports.join(', ')})` : ''),
    );
  }
}

console.log(`\n${filesChanged} file(s) ${write ? 'changed' : 'would change'}, ${report.length} declaration(s).`);
if (write && report.length) {
  writeFileSync('tools/ngmodule-report.json', JSON.stringify(report, null, 2));
  console.log('Report written to tools/ngmodule-report.json');
} else if (write) {
  console.log('Nothing to convert (the existing report was left as it is).');
} else {
  console.log('Dry run. Commit your work first, then run again with --write.');
}