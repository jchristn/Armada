namespace Armada.DemoSeed.Organization
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The repositories of the fleet Product: a made-up shop, small enough to read.
    /// </summary>
    public static class DemoRepositories
    {
        /// <summary>
        /// Where a site of the shop names the design kit it uses.
        /// </summary>
        public const string StylesManifest = "styles/Directory.Build.props";

        // Only named here: a project file would have Armada build it, and these repositories build nothing.
        private const string _Styles = "<Project>\n  <ItemGroup>\n    <PackageReference Include=\"Larkspur.DesignKit\" Version=\"2.3.0\" />\n  </ItemGroup>\n</Project>\n";

        /// <summary>
        /// Files of each repository, by name.
        /// </summary>
        public static Dictionary<string, Dictionary<string, string>> All { get; } = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal)
        {
            ["storefront"] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["README.md"] = "# Storefront\n\nThe shop that customers see. Open `index.html`.\n\nTests: `sh check.sh`\n",
                ["index.html"] = "<!doctype html>\n<title>Larkspur Goods</title>\n<h1>Larkspur Goods</h1>\n<script type=\"module\" src=\"src/cart.js\"></script>\n",
                [StylesManifest] = _Styles,
                ["src/cart.js"] = "export const cart = [];\n\nexport function add(item) {\n  cart.push(item);\n}\n\nexport function total() {\n  return cart.reduce((sum, item) => sum + item.price, 0);\n}\n",
                ["src/checkout.js"] = "import { cart, total } from './cart.js';\n\nexport function open() {\n  return { items: cart, total: total(), first: cart[0].name };\n}\n",
                ["check.sh"] = "#!/bin/sh\nset -e\ntest -f src/cart.js\ntest -f src/checkout.js\necho \"2 checks passed\"\n"
            },
            ["checkout-api"] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["README.md"] = "# Checkout API\n\nTakes an order, asks the payment provider and writes the ledger.\n",
                ["api/orders.ts"] = "export interface Order { id: string; total: number; }\n\nexport function accept(order: Order): boolean {\n  return order.total > 0;\n}\n",
                ["api/refunds.ts"] = "export function refund(paid: number, amount: number): number {\n  return paid - amount;\n}\n",
                ["jobs/ledger-export.ts"] = "export const columns = ['id', 'amount', 'date'];\n"
            },
            ["help-center"] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["README.md"] = "# Help center\n\nThe pages that answer customers.\n",
                [StylesManifest] = _Styles,
                ["docs/returns.md"] = "# Send something back\n\nYou have thirty days. Open the order and choose **Return**.\n",
                ["docs/delivery.md"] = "# Delivery\n\nWe send orders within two working days.\n"
            },
            ["design-kit"] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["README.md"] = "# Design kit\n\nButtons, forms and colors of the shop, published as a package.\n",
                ["Larkspur.DesignKit.csproj"] = "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n    <TargetFramework>net10.0</TargetFramework>\n    <Version>2.3.0</Version>\n    <Authors>Larkspur Goods</Authors>\n    <Description>Buttons, forms and colors of the shop</Description>\n    <IncludeBuildOutput>false</IncludeBuildOutput>\n    <SuppressDependenciesWhenPacking>true</SuppressDependenciesWhenPacking>\n    <NoWarn>NU5128</NoWarn>\n  </PropertyGroup>\n  <ItemGroup>\n    <Content Include=\"src/**\" PackagePath=\"css\" />\n  </ItemGroup>\n</Project>\n",
                [".gitignore"] = "bin/\nobj/\ndist/\n",
                ["CHANGELOG.md"] = "# Changelog\n\n## 2.3.0\n\n- A button can show that it is busy.\n",
                ["src/button.css"] = ".button { border-radius: 6px; padding: 8px 14px; }\n"
            }
        };

        /// <summary>
        /// What a captain should know of a repository.
        /// </summary>
        /// <param name="name">Repository.</param>
        /// <returns>The text.</returns>
        public static string Context(string name)
        {
            return name switch
            {
                "storefront" => "The shop of Larkspur Goods. Plain JavaScript, no build step. Customers see every message, so write them kindly.",
                "checkout-api" => "Orders, payments and refunds. Finance reads the ledger export every month: never change its columns without asking.",
                "help-center" => "Pages for customers. Short sentences, no jargon.",
                _ => "The design kit that the shop and the help center use. It is published, so a breaking change needs a new major version."
            };
        }
    }
}
