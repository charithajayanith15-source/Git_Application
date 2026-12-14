using System;
using UnityEngine;

namespace GitAR
{
    [Serializable]
    public class LessonStep
    {
        public string title;
        [TextArea(2, 5)] public string explanation;
        public string code;
        public string action;
    }

    [Serializable]
    public class GitLesson
    {
        public string title;
        public string objective;
        public LessonStep[] steps;
    }

    [CreateAssetMenu(menuName = "Git AR/Lesson Catalog")]
    public class GitLessonCatalog : ScriptableObject
    {
        public GitLesson[] lessons;

        public static GitLessonCatalog CreateDefault()
        {
            var catalog = CreateInstance<GitLessonCatalog>();
            catalog.lessons = new[]
            {
                Lesson("01 · Working tree to commit", "Trace a file from edit to a permanent snapshot.",
                    Step("Edit a file", "The working tree contains your current files. Editing README.md changes it, but Git has not recorded the change.", "# edit README.md", "Tap the file card to inspect its state."),
                    Step("Stage the change", "The staging area is a review space. Add only the changes you want in the next snapshot.", "git add README.md", "Tap the staging tray to stage the file."),
                    Step("Create a commit", "A commit records the staged snapshot and points to its parent commit.", "git commit -m \"Document setup\"", "Tap the commit node to create the snapshot.")),
                Lesson("02 · Commits form a timeline", "Explain how commit snapshots and parent links preserve history.",
                    Step("Start at the current commit", "HEAD names the commit currently checked out. Each commit points back to its parent.", "git log --oneline", "Tap Next to reveal the parent-linked history."),
                    Step("Follow parent links", "Git stores snapshots and their parent links. The timeline lets you inspect how the project changed.", "A3 ← A2 ← A1", "Tap the highlighted commit to inspect its message."),
                    Step("Compare snapshots", "A diff describes the changes between two snapshots; commits do not overwrite the older history.", "git diff A2 A3", "Toggle the diff layer to compare versions.")),
                Lesson("03 · Branches are movable pointers", "Choose a branch for isolated work and predict where HEAD points.",
                    Step("Create a branch", "A branch is a lightweight name pointing at a commit, not a full copy of the project.", "git branch feature/login", "Tap the branch rail to create a feature path."),
                    Step("Switch to it", "Checking out a branch moves HEAD to that branch so new commits advance its pointer.", "git switch feature/login", "Tap the feature label to move HEAD."),
                    Step("Commit on the branch", "The new commit belongs to the feature history. The main branch pointer stays where it was.", "git commit -am \"Add login\"", "Tap the new commit to advance the feature pointer.")),
                Lesson("04 · Merge and resolve conflicts", "Identify a merge conflict and explain how a resolved merge is recorded.",
                    Step("Merge feature work", "Merging combines histories. If both branches changed the same lines, Git pauses for a decision.", "git merge feature/login", "Tap Merge to bring the branch histories together."),
                    Step("Inspect the conflict", "Conflict markers separate the current and incoming versions. Decide the intended final text; markers are not code.", "<<<<<<< HEAD\ncurrent version\n=======\nincoming version\n>>>>>>> feature/login", "Tap a version to keep, or choose both."),
                    Step("Stage and finish", "After editing the file, stage the resolution and create the merge commit.", "git add app.cs\ngit commit", "Tap Resolve, then create the merge commit.")),
                Lesson("05 · Remotes and pull requests", "Describe how a local branch reaches a remote review and returns integrated changes.",
                    Step("Connect a remote", "A remote is a named URL for a repository hosted elsewhere. Local commits remain local until pushed.", "git remote add origin <url>", "Tap the remote repository to connect."),
                    Step("Publish the branch", "Push sends your branch commits to the remote so collaborators can review them.", "git push -u origin feature/login", "Tap Push to publish the branch."),
                    Step("Review and integrate", "A pull request proposes changes for review. After approval and merge, fetch or pull updates your local history.", "git fetch origin\ngit pull", "Tap the pull request card to review and merge."))
            };
            return catalog;
        }

        static GitLesson Lesson(string title, string objective, params LessonStep[] steps) => new GitLesson { title = title, objective = objective, steps = steps };
        static LessonStep Step(string title, string explanation, string code, string action) => new LessonStep { title = title, explanation = explanation, code = code, action = action };
    }
}
