using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using BlackThunder.UniTest;

namespace BlackThunder.UniTrainCasual.Tests
{
    // A model whose subject lives in its own game world.
    internal abstract class WorldModel : Model
    {
        public GameWorld? World { get; set; }
    }

    // An inline UniTest project whose labs activate the model's world before they run.
    // A model is finished once the designer has created its children, so its world is released then.
    internal abstract class WorldProject<TModel> : CompactProject<TModel> where TModel : WorldModel, new()
    {
        // Content
        protected WorldProject() : base(ExecutionMode.Inline) { }

        public sealed override IEnumerable<CompactLab<TModel>> CreateCompactLabs(TModel model)
        {
            foreach (var lab in NextLabs(model))
                yield return lab;

            model.World?.Dispose();
        }

        protected abstract IEnumerable<CompactLab<TModel>> NextLabs(TModel model);

        // Every lab runs its actor, then the shared state check and its own check.
        protected CompactLab<TModel> Lab(
            string id,
            Action<TModel>? actor,
            Action<TModel>? asserter = null,
            bool toUncontinuable = false) =>
            new(
                id,
                actor: model =>
                {
                    model.World?.Activate();
                    actor?.Invoke(model);
                },
                asserter: model =>
                {
                    model.World?.Activate();
                    AssertState(model);
                    asserter?.Invoke(model);
                },
                toUncontinuable: toUncontinuable);

        protected abstract void AssertState(TModel model);

        // Docs folder of the test file that calls this, for run histories.
        public static string DocsDirectory([CallerFilePath] string path = "") =>
            Path.Combine(Path.GetDirectoryName(path)!, "docs");
    }
}
