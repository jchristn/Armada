namespace Armada.DemoSeed.Organization
{
    using System.Collections.Generic;

    /// <summary>
    /// What the organization worked on in the last weeks.
    /// </summary>
    public static class DemoTasks
    {
        /// <summary>
        /// The work, oldest first. The history goes round when it is longer.
        /// </summary>
        public static IReadOnlyList<DemoTask> All { get; } = new List<DemoTask>
        {
            new DemoTask("storefront", "Show the delivery date on the product page", "The date ignores public holidays."),
            new DemoTask("storefront", "Remember the cart between visits", "A cart from an older version breaks the page."),
            new DemoTask("checkout-api", "Refuse an order without an address", "An address of spaces is accepted."),
            new DemoTask("help-center", "Explain how long a refund takes", "The page still says ten days."),
            new DemoTask("design-kit", "Let a button show that it is busy", "A busy button can still be pressed."),
            new DemoTask("storefront", "Sort search results by price", "Items on sale are sorted by their old price."),
            new DemoTask("checkout-api", "Write the currency to the ledger", "Old rows have no currency and the export fails."),
            new DemoTask("storefront", "Say how many items are left", "A count of one reads 1 items."),
            new DemoTask("help-center", "Add a page about gift cards", "It does not say that a gift card has no end date."),
            new DemoTask("storefront", "Load product pictures only when they are seen", "The first picture is empty until the page moves."),
            new DemoTask("checkout-api", "Answer a repeated order with the first answer", "The second call within a second is still stored."),
            new DemoTask("design-kit", "Give form errors their own color", "The color is too light to read."),
            new DemoTask("storefront", "Keep the filter when going back", "The page number is lost."),
            new DemoTask("checkout-api", "Retry the payment provider once", "The retry sends a new key, so a customer can pay twice."),
            new DemoTask("help-center", "Shorten the delivery page", "The link to the tracking page is gone."),
            new DemoTask("storefront", "Make the menu work with the keyboard", "Escape does not close it."),
            new DemoTask("storefront", "Show prices with tax", "Rounding differs from the checkout by one cent."),
            new DemoTask("checkout-api", "Round amounts the way the ledger does", "Negative amounts round the other way."),
            new DemoTask("design-kit", "Add a wide variant of the dialog", "It is wider than a phone."),
            new DemoTask("storefront", "Say why a voucher was refused", "An expired voucher says it does not exist."),
            new DemoTask("help-center", "Describe how to change an address", "The steps are in the wrong order."),
            new DemoTask("checkout-api", "Limit how often a voucher is tried", "The limit counts for everyone together."),
            new DemoTask("storefront", "Let customers print an order", "The total is cut off on paper."),
            new DemoTask("checkout-api", "Send the receipt after the ledger is written", "A failed mail fails the order.")
        };
    }
}
