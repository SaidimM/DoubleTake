import fs from "node:fs";
import path from "node:path";

const rootDir = process.cwd();
const docsDir = path.join(rootDir, "docs");

const LINE_BUDGETS = {
  "README.md": 160,
  "llms.txt": 120,
  "product": 220,
  "requirements/README.md": 160,
  "requirements": 260,
  "architecture": 220,
  "decisions": 100,
  "design": 200,
  "modules": 220,
  "flows": 180,
  "testing": 200,
  "operations": 220,
};

const SKIP_FILES = new Set(["MVP_SCOPE.md", "PROMO_VIDEO_CONCEPT.md", "DECISIONS.md"]);

const errors = [];

function walkMarkdown(dir, list = []) {
  if (!fs.existsSync(dir)) return list;
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    const full = path.join(dir, entry.name);
    if (entry.isDirectory()) {
      walkMarkdown(full, list);
    } else if (entry.name.endsWith(".md")) {
      list.push(full);
    }
  }
  return list;
}

function getBudget(relPath) {
  if (relPath in LINE_BUDGETS) return LINE_BUDGETS[relPath];
  const top = relPath.split("/")[0];
  return LINE_BUDGETS[top] ?? 260;
}

function checkRelativeLinks(filePath, content) {
  const linkRegex = /\[[^\]]+\]\(([^)]+)\)/g;
  for (const match of content.matchAll(linkRegex)) {
    const rawTarget = match[1].trim();
    if (
      rawTarget.startsWith("http://") ||
      rawTarget.startsWith("https://") ||
      rawTarget.startsWith("#") ||
      rawTarget.startsWith("mailto:")
    ) {
      continue;
    }
    const cleanTarget = rawTarget.split("#")[0];
    if (!cleanTarget) continue;
    const resolved = path.resolve(path.dirname(filePath), cleanTarget);
    if (!fs.existsSync(resolved)) {
      errors.push(
        `Broken relative link in ${path.relative(rootDir, filePath)}: ${rawTarget}`,
      );
    }
  }
}

const readmePath = path.join(docsDir, "README.md");
const llmsPath = path.join(docsDir, "llms.txt");
if (!fs.existsSync(readmePath) || !fs.existsSync(llmsPath)) {
  errors.push("Missing docs/README.md or docs/llms.txt");
} else {
  const readmeContent = fs.readFileSync(readmePath, "utf8");
  const llmsContent = fs.readFileSync(llmsPath, "utf8");
  const llmsLines = llmsContent.split(/\r?\n/).length;
  if (llmsLines > LINE_BUDGETS["llms.txt"]) {
    errors.push(`Line budget exceeded: docs/llms.txt (${llmsLines} > ${LINE_BUDGETS["llms.txt"]})`);
  }

  const reqReadmePath = path.join(docsDir, "requirements", "README.md");
  const reqReadmeContent = fs.existsSync(reqReadmePath)
    ? fs.readFileSync(reqReadmePath, "utf8")
    : "";

  const seenIds = new Map();

  for (const fullPath of walkMarkdown(docsDir)) {
    const rel = path.relative(docsDir, fullPath).replaceAll("\\", "/");
    if (SKIP_FILES.has(rel)) continue;

    const content = fs.readFileSync(fullPath, "utf8");
    const lines = content.split(/\r?\n/);
    const limit = getBudget(rel);

    if (lines.length > limit) {
      errors.push(`Line budget exceeded: docs/${rel} (${lines.length} > ${limit})`);
    }
    if (content.includes("```mermaid")) {
      errors.push(`Raw Mermaid fence forbidden: docs/${rel}`);
    }
    checkRelativeLinks(fullPath, content);

    if (rel !== "README.md") {
      if (!llmsContent.includes(`docs/${rel}`)) {
        errors.push(`Unindexed in docs/llms.txt: docs/${rel}`);
      }
      const top = rel.split("/")[0];
      if (
        ["product", "architecture", "decisions", "design", "modules", "flows", "testing", "operations"].includes(
          top,
        ) &&
        !readmeContent.includes(rel)
      ) {
        errors.push(`Unlinked in docs/README.md: docs/${rel}`);
      }
      if (top === "requirements") {
        if (rel === "requirements/README.md") {
          if (!readmeContent.includes("requirements/README.md")) {
            errors.push("docs/requirements/README.md not linked in docs/README.md");
          }
        } else if (!reqReadmeContent.includes(path.basename(rel))) {
          errors.push(`docs/${rel} not linked in docs/requirements/README.md`);
        }
      }
    }

    if (rel.startsWith("requirements/") && rel !== "requirements/README.md" && rel !== "requirements/domain-glossary.md") {
      lines.forEach((line, idx) => {
        const lineNo = idx + 1;
        const reqMatch = line.match(/^###\s+`(REQ-[A-Z]+-\d+)`\s+`\[(Live|Target|Deferred)\]`/);
        if (reqMatch) {
          const id = reqMatch[1];
          if (seenIds.has(id)) errors.push(`Duplicate ID ${id} in docs/${rel}:${lineNo} (prev ${seenIds.get(id)})`);
          seenIds.set(id, `docs/${rel}:${lineNo}`);
        } else if (/^###\s+`REQ-/.test(line)) {
          errors.push(`REQ missing valid status tag in docs/${rel}:${lineNo}`);
        }

        const nfrMatch = line.match(/^-\s+\*\*`(NFR-[A-Z]+-\d+)`\s+`\[(Live|Target|Deferred)\]`/);
        if (nfrMatch) {
          const id = nfrMatch[1];
          if (seenIds.has(id)) errors.push(`Duplicate ID ${id} in docs/${rel}:${lineNo} (prev ${seenIds.get(id)})`);
          seenIds.set(id, `docs/${rel}:${lineNo}`);
        } else if (/^-\s+\*\*`NFR-/.test(line)) {
          errors.push(`NFR missing valid status tag in docs/${rel}:${lineNo}`);
        }

        const acMatch = line.match(/^\|\s*`(AC-\d+)`\s*\|\s*`\[(Live|Target|Deferred)\]`\s*\|/);
        if (acMatch) {
          const id = acMatch[1];
          if (seenIds.has(id)) errors.push(`Duplicate ID ${id} in docs/${rel}:${lineNo} (prev ${seenIds.get(id)})`);
          seenIds.set(id, `docs/${rel}:${lineNo}`);
        } else if (/^\|\s*`AC-/.test(line)) {
          errors.push(`AC missing valid status tag in docs/${rel}:${lineNo}`);
        }
      });
    }
  }
}

if (errors.length > 0) {
  console.error("docs:check FAILED:");
  for (const err of errors) console.error(`  - ${err}`);
  process.exit(1);
}

console.log(`docs:check PASSED (${path.basename(rootDir)})`);
