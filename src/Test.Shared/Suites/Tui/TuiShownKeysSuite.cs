namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Tui.Input;
    using Armada.Tui.Widgets;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using TUIKit.Input;
    using TUIKit.Widgets;
    using Button = Armada.Tui.Widgets.Button;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// A key that a screen shows does what it says: something handles it, and no grid on the screen takes it first.
    /// </summary>
    public sealed class TuiShownKeysSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.ShownKeys";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                TuiCase.Sync(Suite, "every_shown_key", "Every key on a button or in the hints of every route has a handler, and no screen uses a key of the grid it shows", EveryShownKey)
            };
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI shown keys", cases: cases);
        }

        private static void EveryShownKey()
        {
            SortedSet<string> problems = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string path in TuiDisplaySuite.AllPaths()) Check(new TuiFocusRoute(path, 170, 50, () => TuiFixtures.SignedInServer()), problems);
            foreach (TuiFocusRoute route in TuiFocusSweepSuite.DataRoutes()) Check(route, problems);
            AssertEqual(0, problems.Count, "keys that do not do what the screen says:\n" + String.Join("\n", problems));
        }

        private static void Check(TuiFocusRoute route, SortedSet<string> problems)
        {
            using TuiTestHost host = TuiCase.SignedIn(route.Width, route.Height, route.Path, route.Stub());
            host.SettleRequests();
            host.Screen();
            for (int i = 0; i < 4 && host.Tui.Context.Modals.IsModalOpen; i++) host.Press("esc");
            if (host.Tui.Shell.Screen == null) return;
            List<IWidget> widgets = new List<IWidget>();
            Collect(host.Tui.Shell.Screen, widgets);
            bool grid = widgets.Any(w => w.GetType().IsGenericType && w.GetType().GetGenericTypeDefinition() == typeof(ArmadaGrid<>));
            string name = host.Tui.Shell.Screen.GetType().Name + " " + route.Path;
            List<ArmadaCommand> commands = host.Tui.Shell.Screen.Commands().ToList();

            if (grid)
            {
                foreach (ArmadaCommand command in commands)
                {
                    foreach (KeyGesture gesture in command.Gestures.Where(g => !g.IsSequence && g.Strokes[0].Code == KeyCode.Character && g.Strokes[0].Modifiers == KeyModifiers.None && GridKeys.Contains((char)g.Strokes[0].Rune)))
                        problems.Add(name + ": " + gesture.Text + " (" + command.Title + ") is a key of the grid");
                }
            }

            foreach (IGrouping<string, ArmadaCommand> same in commands.Where(c => c.Visible && c.Enabled).SelectMany(c => c.Gestures.Select(g => new KeyValuePair<string, ArmadaCommand>(g.Text, c))).GroupBy(p => p.Key, p => p.Value).Where(g => g.Count() > 1))
                problems.Add(name + ": " + same.Key + " is the key of " + String.Join(" and ", same.Select(c => c.Title)));

            List<KeyValuePair<string, string>> shown = host.Tui.Shell.Screen.Hints.ToList();
            shown.AddRange(widgets.OfType<Button>().Where(b => b.Visible && !String.IsNullOrEmpty(b.Hint)).Select(b => new KeyValuePair<string, string>(b.Hint!, b.Label)));
            foreach (KeyValuePair<string, string> hint in shown)
            {
                KeyStroke? stroke = Stroke(hint.Key);
                if (stroke == null) continue;
                KeyEvent key = new KeyEvent(stroke.Code, stroke.Rune, stroke.Modifiers);
                if (commands.Concat(host.Tui.Context.Commands.All()).Any(c => c.Gestures.Any(g => !g.IsSequence && g.Strokes[0].Matches(key)))) continue;
                // A key of one pane or field works once that has the focus.
                if (!host.Tui.Shell.Screen.HandleKey(key) && !widgets.OfType<IFocusable>().Any(w => w.HandleKey(key))) problems.Add(name + ": " + hint.Key + " (" + hint.Value + ") has no handler");
                for (int i = 0; i < 4 && host.Tui.Context.Modals.IsModalOpen; i++) host.Press("esc");
                if (host.Tui.Shell.Screen == null) return;
            }
        }

        // Keys written as a pair or a word ("[ ]", "Up/Down") are not one stroke and are left to the suites of their screens.
        private static KeyStroke? Stroke(string label)
        {
            try
            {
                KeyGesture gesture = new KeyGesture(label);
                return gesture.IsSequence || gesture.Strokes[0].Code == KeyCode.Enter || gesture.Strokes[0].Code == KeyCode.Tab || gesture.Strokes[0].Code == KeyCode.Escape ? null : gesture.Strokes[0];
            }
            catch (FormatException)
            {
                return null;
            }
        }

        private static void Collect(IWidget widget, List<IWidget> widgets)
        {
            widgets.Add(widget);
            if (widget is IFocusScopeOwner owner)
            {
                foreach (IWidget child in owner.Scope.Children) Collect(child, widgets);
            }
        }
    }
}
