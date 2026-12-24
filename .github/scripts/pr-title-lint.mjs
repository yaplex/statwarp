// Validates a PR title against the required format.
//
// CLI usage: node pr-title-lint.mjs "<pr title>"   (exits 1 with a message on failure)

const TYPES = ["feat", "fix", "refactor", "chore", "docs", "test"];
const SCOPE = "[a-z0-9-]+";

const PATTERN = new RegExp(
  `^(${TYPES.join("|")})\\(${SCOPE}\\): .+?(?: \\[#\\d+\\])?$`,
);

export function validateTitle(title) {
  if (PATTERN.test(title)) {
    return { ok: true };
  }
  return {
    ok: false,
    message: [
      `PR title does not match the required format: "${title}"`,
      "",
      "Expected: <type>(<scope>): <short summary> [issue-id]",
      `  types:  ${TYPES.join(" | ")}`,
      "  scope:  any lowercase word, e.g. api, ui, infra",
      "  issue-id: optional, GitHub issue number as #<number>",
      "  e.g.    feat(infra): deploy API to Azure Container Apps [#2]",
      "  e.g.    fix(ui): weight chart axis labels",
    ].join("\n"),
  };
}

const title = process.argv[2] ?? "";
const result = validateTitle(title);
if (result.ok) {
  console.log(`PR title OK: "${title}"`);
} else {
  console.error(result.message);
  process.exit(1);
}
