namespace Test.Shared.Suites.Harbor
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Harbor;
    using Avalonia.Automation;
    using Avalonia.Automation.Peers;
    using Avalonia.Controls;
    using Avalonia.Input;
    using Avalonia.VisualTree;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.Tui;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The Harbor app's keyboard order, on a headless Avalonia platform: in a detail grid (the Status window's Overview,
    /// About, the sign-in rows) Tab moves through the controls a person can act on, and a read-only value (a name, an ID,
    /// an address, a status) is no Tab stop while a screen reader still reads it with its row label.
    /// </summary>
    public sealed class HarborKeyboardSuite : IArmadaTestSuite
    {
        private const string Suite = "Harbor.Keyboard";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            cases.Add(TuiCase.Async(Suite, "read_only_values_are_not_tab_stops", "Tab in a detail grid stops only on buttons and editable fields; values keep their label for a screen reader", () => HarborHeadlessPlatform.RunAsync(CheckDetailGrid)));
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Harbor app: keyboard order", cases: cases);
        }

        private static void CheckDetailGrid()
        {
            Grid grid = HarborUi.DetailGrid();
            SelectableTextBlock name = HarborUi.AddRow(grid, "Harbor", "my-mac");
            CopyableIdText id = HarborUi.AddIdRow(grid, "Harbor ID", "hbr_abc");
            UrlTextBox address = HarborUi.AddUrlRow(grid, "Admiral address", "wss://admiral.example/harbor");
            SelectableTextBlock health = HarborUi.AddRow(grid, "Health", "Healthy");
            UrlTextBox editable = HarborUi.AddControlRow(grid, "Dashboard address", new UrlTextBox("https://admiral.example/dashboard", "Dashboard address"));
            Button measure = HarborUi.Button("Measure Again", () => { });
            StackPanel page = new StackPanel();
            page.Children.Add(grid);
            page.Children.Add(measure);

            Window window = new Window { Content = page, Width = 800, Height = 600 };
            window.Show();
            try
            {
                List<IInputElement> stops = TabStops(window);
                List<string> names = stops.Select(Describe).ToList();
                string order = String.Join(" > ", names);

                AssertFalse(stops.Contains(name), "the Harbor name is no Tab stop (" + order + ")");
                AssertFalse(stops.Contains(health), "the health value is no Tab stop (" + order + ")");
                AssertFalse(stops.Contains(address.Input), "a read-only address is no Tab stop (" + order + ")");
                AssertFalse(stops.OfType<SelectableTextBlock>().Any(), "no selectable text is a Tab stop (" + order + ")");
                AssertTrue(stops.OfType<Button>().Any(b => b.GetVisualAncestors().Contains(id)), "the ID's copy button is a Tab stop (" + order + ")");
                AssertTrue(stops.Contains(address.ValidateButton), "the read-only address's Validate button is a Tab stop (" + order + ")");
                AssertTrue(stops.Contains(editable.Input), "an editable address is a Tab stop (" + order + ")");
                AssertTrue(stops.Contains(measure), "a button is a Tab stop (" + order + ")");
                AssertEqual(5, stops.Count, "Tab stops: copy, Validate, field, Validate, button (" + order + ")");

                AssertTrue(name.Focusable, "a value can still take focus by a click, to select its text");
                AssertEqual("Harbor", (AutomationProperties.GetLabeledBy(name) as TextBlock)?.Text, "the value is labelled by its row");
                AutomationPeer peer = ControlAutomationPeer.CreatePeerForElement(health);
                AssertEqual("Healthy", peer.GetName(), "a screen reader reads the value");
                AssertEqual("Admiral address", AutomationProperties.GetName(address.Input), "a read-only address keeps its accessible name");
            }
            finally
            {
                window.Close();
            }
        }

        private static List<IInputElement> TabStops(Window window)
        {
            // Walk Tab from the first focusable element until it comes round again, as a person pressing Tab would.
            List<IInputElement> stops = new List<IInputElement>();
            IFocusManager focus = window.FocusManager ?? throw new InvalidOperationException("the window has no focus manager");
            IInputElement? current = focus.FindFirstFocusableElement();
            current?.Focus(NavigationMethod.Tab);
            while (current != null && !stops.Contains(current) && stops.Count < 50)
            {
                stops.Add(current);
                if (!focus.TryMoveFocus(NavigationDirection.Next)) break;
                current = focus.GetFocusedElement();
            }

            return stops;
        }

        private static string Describe(IInputElement element)
        {
            string type = element.GetType().Name;
            if (element is Button button && button.Content is string text) return type + " " + text;
            if (element is Control control && AutomationProperties.GetName(control) is string accessible && accessible.Length > 0) return type + " " + accessible;
            return type;
        }
    }
}
