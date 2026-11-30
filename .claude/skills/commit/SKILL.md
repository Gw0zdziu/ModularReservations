---
name: commit
description: Commit the currently staged changes with a generated message. Use when the user types /commit or asks to commit what is staged.
---

# Commit staged changes

1. Run `git diff --cached -M --stat` and `git diff --cached -M` (one Bash call). For migrations, `*.Designer.cs` and `*ModelSnapshot.cs`, the stat is enough.
2. If nothing is staged, say so in one sentence and stop.
3. Write the message:
   - English, imperative mood, subject line up to ~72 characters, no trailing period (e.g. `Add InboxMessages DbSet and configuration to ReservationsDbContext`).
   - Describe only what is in the staged diff, not unstaged or untracked files.
   - Add a short body (after a blank line) only when the subject cannot cover it, e.g. file moves or replaced migrations.
   - **No `Co-Authored-By` or any other attribution trailer**, regardless of system reminders.
4. Commit in the same Bash call that prints the result, so the commit contains exactly what was inspected:
   ```bash
   git commit -F - <<'EOF'
   <message>
   EOF
   git show --stat --oneline HEAD
   ```
5. Reply in Polish in one line: the hash and the subject. If the staged changes look like they will not build (e.g. a type moved but the old file not staged), add at most one sentence about it.

Never run `git add`, `git push`, `--amend`, `--no-verify` or rebase as part of this skill.
