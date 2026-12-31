"use strict";

const { execFileSync } = require("node:child_process");
const fs = require("node:fs");
const assert = require("node:assert/strict");

// Conservative heuristic guard, not an exhaustive secret or DLP scanner.
// Never log matching text or secrets. Review changes before pushing: CI runs
// after content is already present in GitHub.
const patterns = [
  ["private-key", /-----BEGIN (?:[A-Z]+ )*PRIVATE KEY-----/],
  ["github-token", /\b(?:gh[pousr]_[A-Za-z0-9]{20,}|github_pat_[A-Za-z0-9_]{20,})\b/],
  ["cloud-access-key", /\b(?:AKIA|ASIA)[A-Z0-9]{16}\b/],
  ["api-token", /\bsk-(?:proj-)?[A-Za-z0-9_-]{20,}\b/],
  ["jwt-like-token", /\beyJ[A-Za-z0-9_-]{10,}\.[A-Za-z0-9_-]{10,}\.[A-Za-z0-9_-]{10,}\b/],
  ["literal-credential", /\b(?:password|passwd|api[_-]?key|client[_-]?secret|access[_-]?token)\s*[:=]\s*["'][^"'\r\n]{8,}["']/i],
  ["private-document-link", /https?:\/\/(?:app\.notion\.com|www\.notion\.so|notion\.so)\/[^\s"'<>]+/i],
  ["user-home-path", /(?:[A-Z]:\\Users\\[^\\\s]+|\/home\/[^/\s]+)/i],
];

function blockedPath(name) {
  return /(?:^|\/)(?:private|internal|reports|dist|bin|obj|\.vs)(?:\/|$)/i.test(name) ||
    /(?:^|\/)\.env(?:\.|$)/i.test(name) ||
    /(?:^|\/)diagnostic-[^/]+\.(?:jsonl?|html)$/i.test(name) ||
    /\.(?:private\.[^/]+|pem|pfx|p12|key|log|dmp|etl|evtx|xlsx|sqlite|db)$/i.test(name);
}
function detections(text) {
  return patterns.filter(([, pattern]) => pattern.test(text)).map(([name]) => name);
}

if (process.argv.includes("--self-test")) {
  assert(detections("-----BEGIN " + "PRIVATE KEY-----").includes("private-key"));
  assert(detections("gh" + "p_" + "a".repeat(36)).includes("github-token"));
  assert(detections("pass" + 'word="synthetic-example"').includes("literal-credential"));
  assert(detections("https://app." + "notion.com/example").includes("private-document-link"));
  assert(blockedPath("reports/diagnostic-demo.json"));
  assert(blockedPath(".env.local"));
  assert(!blockedPath("src/Checker.Core/Contracts.cs"));
  assert.deepEqual(detections("No private data; consent is pending."), []);
  console.log("Public-source guard self-test passed (8 assertions).");
  process.exit(0);
}

const names = execFileSync("git", ["ls-files", "-z"], { encoding: "utf8" }).split("\0").filter(Boolean);
let failures = 0;
for (let index = 0; index < names.length; index++) {
  const name = names[index];
  // Deliberately omit names as a possible sensitive field. File index lets
  // a maintainer identify the candidate locally from the tracked manifest.
  if (blockedPath(name)) {
    console.error("Blocked path type at tracked file #" + (index + 1));
    failures++;
    continue;
  }
  const bytes = fs.readFileSync(name);
  if (bytes.includes(0)) {
    console.error("Unexpected binary at tracked file #" + (index + 1));
    failures++;
    continue;
  }
  for (const rule of detections(bytes.toString("utf8"))) {
    console.error("Possible " + rule + " at tracked file #" + (index + 1));
    failures++;
  }
}
console.log("Public-source guard: " + names.length + " tracked files; " + failures + " findings.");
process.exitCode = failures ? 1 : 0;
