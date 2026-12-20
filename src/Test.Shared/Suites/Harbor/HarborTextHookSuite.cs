namespace Test.Shared.Suites.Harbor
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Harbor;
    using Armada.Core.Services.Localization;
    using Armada.Harbor;
    using Avalonia.Automation;
    using Avalonia.Controls;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.Tui;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The Harbor app's translation hook itself (<see cref="HarborText"/>), on a headless Avalonia platform: text is
    /// translated as a control's property is set, data marked verbatim is left alone, a language change translates the
    /// text on screen again without touching text the code replaced, and messages from Core are worded with their values.
    /// </summary>
    public sealed class HarborTextHookSuite : IArmadaTestSuite
    {
        private const string Suite = "Harbor.TextHook";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            cases.Add(TuiCase.Async(Suite, "hook_translates_and_retranslates", "Set text is translated, verbatim text is not, a language change re-translates what is shown, and Core messages are worded", RunAsync));
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Harbor app: the translation hook", cases: cases);
        }

        private static Task RunAsync()
        {
            // Avalonia binds its dispatcher to the thread that sets it up, so the platform and the checks get a thread of
            // their own.
            Exception? failure = null;
            string step = "setup";
            Thread thread = new Thread(() =>
            {
                try
                {
                    HarborTextTestApp.BuildAvaloniaApp().SetupWithoutStarting();
                    step = "checks";
                    Check();
                    step = "done";
                }
                catch (Exception ex)
                {
                    failure = ex;
                }
            });
            thread.IsBackground = true;
            thread.Start();
            if (!thread.Join(TimeSpan.FromMinutes(2))) throw new AssertionException("the hook test did not finish; last step: " + step);
            if (failure != null) throw new AssertionException("the hook test failed in " + step + ": " + failure);
            return Task.CompletedTask;
        }

        private static void Check()
        {
            HarborText.Install();
            try
            {
                AssertEqual("de", HarborText.Apply("de"), "German chosen");

                TextBlock label = new TextBlock { Text = "Settings" };
                AssertEqual("Einstellungen", label.Text, "a label is translated when set");
                Button button = new Button { Content = "Settings" };
                AssertEqual("Einstellungen", button.Content as string, "button content");
                ToolTip.SetTip(button, "Settings");
                AssertEqual("Einstellungen", ToolTip.GetTip(button) as string, "tooltip");
                AutomationProperties.SetName(label, "Settings");
                AssertEqual("Einstellungen", AutomationProperties.GetName(label), "accessible name");
                TextBox box = new TextBox { PlaceholderText = "Settings" };
                AssertEqual("Einstellungen", box.PlaceholderText, "placeholder");

                TextBlock data = new TextBlock();
                HarborText.SetVerbatim(data, true);
                data.Text = "Settings";
                AssertEqual("Settings", data.Text, "a verbatim control shows data as it is");

                TextBlock unknown = new TextBlock { Text = "zzq not a catalog text" };
                AssertEqual("zzq not a catalog text", unknown.Text, "text the catalog lacks stays as written");

                TextBlock replaced = new TextBlock { Text = "Settings" };
                replaced.Text = "Status";
                AssertEqual(HarborText.T("Status"), replaced.Text, "a second text is translated too");

                AssertEqual("ja", HarborText.Apply("ja"), "Japanese chosen");
                AssertEqual(HarborText.T("Settings"), label.Text, "a language change re-translates the label");
                AssertTrue(label.Text != "Einstellungen" && label.Text != "Settings", "Japanese label: " + label.Text);
                AssertEqual(HarborText.T("Settings"), button.Content as string, "and the button");
                AssertEqual("Settings", data.Text, "verbatim text stays after a change");
                AssertEqual(HarborText.T("Status"), replaced.Text, "the replaced text is re-translated from its own English");

                HarborText.Apply("de");
                HarborFreezeNotice? notice = HarborFreezeNotice.For(new List<HarborJobInfo>(), true, null);
                AssertTrue(notice != null, "a freeze notice");
                AssertEqual("Alle Arbeit ist eingefroren", HarborText.Say(notice!.TitleMessage), "freeze title in German");
                AssertEqual("All work is frozen", notice.Title, "the English text stays for logs");
                ServerMessage detail = HarborRefusalText.DetailMessage(null, TimeSpan.FromSeconds(10));
                string worded = HarborText.Say(detail, "delay", HarborText.Say(HarborReconnectPolicy.DescribeMessage(TimeSpan.FromSeconds(10))));
                AssertTrue(worded.StartsWith(HarborText.T(HarborMessages.NoReason), StringComparison.Ordinal), "a fixed phrase value is translated: " + worded);
                AssertTrue(worded.Contains("10 Sekunden", StringComparison.Ordinal) && worded.Contains("Trennen", StringComparison.Ordinal), "refusal detail in German: " + worded);
                AssertEqual("Could not copy the log: none", HarborText.English("Could not copy the {{what}}: {{error}}", "what", "log", "error", "none"), "records stay English");
                AssertEqual(String.Empty, HarborText.Say(null), "no message, no text");
            }
            finally
            {
                HarborText.Apply("en");
            }
        }
    }
}
