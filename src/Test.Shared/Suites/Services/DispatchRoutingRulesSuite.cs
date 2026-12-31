namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Services.Routing;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The rules that read what a dispatch asks for, over a table of titles and briefs. A wrong reroute is worse than a missed
    /// one, so every software case must find nothing at all.
    /// </summary>
    public sealed class DispatchRoutingRulesSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.DispatchRoutingRules";
        private const string Stays = "";

        private static readonly string _Feature =
            "GOAL\nAdd a retry button to the voyage page so that an operator can restart a failed voyage.\n\nBEHAVIOR\n- The button calls POST /api/v1/voyages/{id}/retry.\n\n" +
            "VERIFY\n- Run build-all.sh and push the images to the registry.\n- Run ./scripts/smoke.sh.\n\nLIMITS\nDo not deploy to production.";

        // Id | expected rule, empty when the work stays with Build | title | brief | mode | owned paths
        private static readonly string?[][] _Cases = new string?[][]
        {
            // The four dispatches that went to the wrong employee.
            Row("real_1", "operate.script", "Run build-all.sh v2.1.0 at fc33a0fb2 and verify the pushed images", "Run build-all.sh v2.1.0 from commit fc33a0fb2. Confirm that every image is in the registry for both platforms and report the digests."),
            Row("real_2", "operate.script", "Run build-all.sh v2.1.0 at 0aeff3d5e and verify the pushed images", "GOAL\nBuild and push the v2.1.0 images.\n\nSTEPS\n1. Run `build-all.sh v2.1.0`.\n2. Check each pushed tag with `docker buildx imagetools inspect`.\n\nLIMITS\nDo not change any file."),
            Row("real_3", "operate.script", "[DevOps] Run build-all.sh v2.1.0 at 2c74694e4 and verify the pushed images", "The earlier run stopped halfway. Run it again and report what was pushed."),
            Row("real_4", "operate.script", "Run build-all.sh v2.1.0 and verify the pushed images", null),

            Row("image_push", "operate.images", "Build and push the v2.0.0 images", "Push them to Docker Hub."),
            Row("image_push_registry", "operate.images", "Push the server image to the registry", null),
            Row("image_retag", "operate.images", "Retag the v2.0.0 images as latest", null),
            Row("image_build_docker", "operate.images", "Build the docker images for v2.1.0", null),
            Row("deploy_staging", "operate.deploy", "Deploy v2.1.0 to staging", "Use the compose file on the staging host."),
            Row("deploy_rollback", "operate.deploy", "Roll back production to v2.0.3", null),
            Row("server_restart", "operate.server", "Restart the nginx container on the staging host", null),
            Row("server_scale", "operate.server", "Scale the workers in the staging cluster to 4", null),
            Row("script_named", "operate.script", "Run the database backup script on the staging host", null),
            Row("script_path", "operate.script", "Execute scripts/linux/install.sh on the demo host", null),
            Row("script_kubectl", "operate.script", "Run kubectl rollout status for the Admiral", null),
            Row("from_brief", "operate.script", "Nightly images", "Run build-all.sh v2.1.0-nightly and report the digests."),
            Row("fleet_prefix", "operate.script", "Fleet action: Run cleanup.sh on every vessel", null),

            Row("files_dockerfile", "operate.files", "Pin the base image in the Dockerfile", null, null, "docker/Dockerfile"),
            Row("files_ci", "operate.files", "Update the GitHub Actions workflows to Node 24", null, null, ".github/workflows/build.yml"),
            Row("files_k8s", "operate.files", "Raise the memory limit", "Set the memory limit of the Admiral to 1 GiB.", null, "deploy/k8s/admiral.yaml"),
            Row("files_paths_only", "operate.files", "Change the memory limit to 1 GiB", null, null, "k8s/admiral.yaml"),

            Row("tests_only", "test.add", "Add unit tests for the parser", "Cover the empty input and the long line."),
            Row("tests_missing", "test.add", "Write missing integration tests for the landing service", null, null, "src/Test.Shared/Suites/Services/LandingSuite.cs"),
            Row("lint_only", "lint.fix", "Fix lint errors in the dashboard", null),
            Row("lint_eslint", "lint.fix", "Fix all eslint warnings", null),
            Row("docs_only", "document.write", "Write documentation for the REST API", null),
            Row("docs_readme", "document.write", "Update the README with the new install steps", null, null, "README.md"),
            Row("docs_how", "document.write", "Document how standing orders work", null),
            Row("security_review", "security.review", "Security review of the login flow", null),
            Row("security_audit", "security.review", "Audit the token store for vulnerabilities", null, "Audit"),
            Row("usability_review", "usability.review", "Do a usability review of the dispatch page", null),
            Row("accessibility_review", "usability.review", "Review the settings page for accessibility", null),
            Row("code_review", "judge.review", "Review the changes on branch feature-x", null),
            Row("code_review_pr", "judge.review", "Code review of the landing service", null),
            Row("research_which", "research.question", "Which vector database fits our size?", null),
            Row("research_compare", "research.question", "Compare the options for sending email", null, "Research"),
            Row("triage_issues", "triage.items", "Triage the open GitHub issues", null),
            Row("triage_backlog", "triage.items", "Triage the backlog", null),
            Row("requirements", "specify.requirements", "Write the requirements for team billing", null),
            Row("user_stories", "specify.requirements", "Draft user stories for the mobile inbox", null),
            Row("plan_only", "plan.only", "Plan the move to PostgreSQL", null),
            Row("plan_breakdown", "plan.only", "Break down the billing work into missions", null),
            Row("release_version", "release.versioned", "Release v2.2.0", null),
            Row("release_nuget", "release.versioned", "Publish the packages to NuGet", null),
            Row("release_cut", "release.versioned", "Cut a new release", null),

            Row("mixed_title", "mixed.build_operate", "Fix the tag check in build-all.sh and push the v2.1.0 images", null),
            Row("mixed_deploy", "mixed.build_operate", "Add the health endpoint, then deploy v2.1.0 to staging", null),
            Row("mixed_brief", "mixed.build_operate", "Add a health endpoint", "Add GET /healthz to the API. Then deploy v2.1.0 to production."),
            Row("mixed_run_and_fix", "mixed.build_operate", "Run build-all.sh v2.1.0", "Run build-all.sh v2.1.0. Fix the code in src/Tag.cs when the tag is wrong."),

            // A title some clients cut from the start of the brief.
            Row("cut_title", "operate.script", "Run build-all.sh v2.1.0 at fc33a0fb2 on the build host of the team and verify th", "Run build-all.sh v2.1.0 at fc33a0fb2 on the build host of the team and verify the pushed images. Report the digests."),
            Row("cut_title_software", Stays, "Push the image of the current release to the registry of the whole company in on", "Push the image of the current release to the registry of the whole company in one step when the user asks for it."),
            Row("cut_title_lines", "lint.fix", "Fix all eslint warnings\n\nKeep the rules as they", "Fix all eslint warnings\n\nKeep the rules as they are."),

            // Software work that only mentions something else.
            Row("build_crash", Stays, "Fix the crash when build-all.sh gets no tag", "Print the usage and exit 2 instead."),
            Row("build_feature_brief", Stays, "Add a retry button to the voyage page", _Feature),
            Row("build_script_tag", Stays, "Make build-all.sh refuse a tag without a v", null),
            Row("build_docker_support", Stays, "Add Docker support to the vessel importer", null),
            Row("build_docker_parser", Stays, "Fix the Dockerfile parser when a line ends in a backslash", null),
            Row("build_deploy_button", Stays, "Deploy button does nothing on the release page", null),
            Row("build_run_history", Stays, "Run history page shows the wrong times", null),
            Row("build_run_script_ui", Stays, "Add a button that runs a script on the vessel", null),
            Row("build_image_upload", Stays, "Add image upload to the profile page", null),
            Row("build_image_resizer", Stays, "Build an image resizer for avatars", null),
            Row("build_push_notifications", Stays, "Push notifications for finished voyages", null),
            Row("build_push_retry", Stays, "Retry the image push when the registry times out", null),
            Row("build_with_tests", Stays, "Implement the rate limiter and add tests", null),
            Row("build_failing_test", Stays, "Fix the failing test in the landing suite", null),
            Row("build_test_connection", Stays, "Add a test connection button to the vault page", null),
            Row("build_test_runner", Stays, "Add a retry to the test runner", null),
            Row("build_with_docs", Stays, "Add a REST route for exports and document it", null),
            Row("build_docs_page", Stays, "Fix the crash of the documentation page", null),
            Row("build_doc_viewer", Stays, "Add search to the docs viewer", null),
            Row("build_security_fix", Stays, "Fix the SQL injection in the search route", null),
            Row("build_security_headers", Stays, "Add security headers to every response", null),
            Row("build_security_findings", Stays, "Fix the findings of the security review", null),
            Row("build_security_page", Stays, "Add a security review page to the dashboard", null),
            Row("build_lint_rule", Stays, "Add a lint rule for tuples", null),
            Row("build_lint_stage", Stays, "Fix the crash of the Lint stage", null),
            Row("build_accessibility_fix", Stays, "Fix the accessibility of the dispatch form", null),
            Row("build_review_page", Stays, "Review page crashes on an empty diff", null),
            Row("build_code_review_feature", Stays, "Add code review comments to the diff view", null),
            Row("build_research_mode", Stays, "Add a Research mode to missions", null),
            Row("build_triage_screen", Stays, "Triage screen does not load", null),
            Row("build_requirements_file", Stays, "Update requirements.txt to Flask 3", null),
            Row("build_requirements_check", Stays, "Validate the requirements field of a mission", null),
            Row("build_plan_parser", Stays, "Fix the plan parser", null),
            Row("build_plan_page", Stays, "Plan page shows no slices", null),
            Row("build_release_page", Stays, "Release page shows the wrong version", null),
            Row("build_release_notes", Stays, "Generate release notes from merged voyages", null),
            Row("build_deploy_code", Stays, "Implement deployment tracking for vessels", null),
            Row("build_operate_duty", Stays, "Add the Operate duty and the built-in DevOps Engineer", "Add a duty for work that runs scripts, pushes images and deploys.\n\nVERIFY\nRun the suites."),
            Row("build_onboarding_docker", Stays, "Onboarding: Dockerfile and image build scripts", "Add a Dockerfile and build scripts for the onboarding service in src/Armada.Onboarding."),
            Row("build_dockerfile_and_code", Stays, "Update the Dockerfile and the server for .NET 10", null, null, "docker/Dockerfile;src/Armada.Server/Program.cs"),
            Row("build_server_code", Stays, "Restart the server automatically when settings change", null),
            Row("build_scale_code", Stays, "Scale the thumbnail to the width of the card", null),
            Row("build_start_page", Stays, "Start page is blank after login", null),
            Row("build_verify_images", Stays, "Verify image digests before a dock starts", null),
            Row("build_detect", Stays, "Detect work sent to the wrong employee", "Run build-all.sh v2.1.0 went to the Software Engineer four times. Add one check that all dispatch paths share.\n\nLIMITS\nNo image pushes, deployments or publishing."),
            Row("build_not_deploy", Stays, "Change the login text", "Change the text on the login page. Do not deploy it. Do not push images."),
            Row("build_code_block", Stays, "Print a usage line", "Print this when no tag is given:\n```\nRun build-all.sh v2.1.0\n```"),
            Row("build_quoted", Stays, "Show an example command on the dispatch page", "> Deploy v2.1.0 to production\n\nShow the text above as a hint."),
            Row("build_images_parallel", Stays, "Push images in parallel in build-all.sh", null),
            Row("build_tag_images", Stays, "Tag images with the commit", null),
            Row("build_script_in_ci", Stays, "Run build-all.sh in CI", null),
            Row("build_script_nightly", Stays, "Run cleanup.sh every night", null),
            Row("build_deploy_on_merge", Stays, "Deploy to production on merge", null),
            Row("build_restart_after", Stays, "Restart the services after an update", null),
            Row("build_namespace", Stays, "Restore the namespace declaration in the generated client", null),
            Row("build_k8s_client", Stays, "Upgrade the Kubernetes client to 15", null),
            Row("build_registry_client", Stays, "Upgrade the registry client", null),
            Row("build_restart_dashboard", Stays, "Restart servers from the dashboard", null),
            Row("build_formatting", Stays, "Fix the formatting of dates in the voyage list", null),
            Row("build_docs_link", Stays, "Add a link to the docs", null),
            Row("build_docs_search", Stays, "Fix the search in the docs", null),
            Row("build_scan_uploads", Stays, "Scan uploads for secrets", null),
            Row("build_check_headers", Stays, "Check security headers in every response", null),
            Row("build_audit_events", Stays, "Audit security events to the event table", null),
            Row("build_can_we", Stays, "Can we add a dark mode?", null),
            Row("build_compare_values", Stays, "Compare providers by name in the usage table", null),
            Row("build_triage_auto", Stays, "Triage new issues automatically", null),
            Row("build_docker_nonroot", Stays, "Run docker containers as non-root", null),
            Row("build_terraform_docks", Stays, "Run terraform in docks", null),
            Row("build_sandbox_script", Stays, "Run the linked script in a sandbox", null),
            Row("build_deploy_missions", Stays, "Deploy missions to Kubernetes", null),
            Row("build_images_each_vessel", Stays, "Build docker images for each vessel", null),
            Row("build_dockerfile_every_new", Stays, "Add a Dockerfile to every new vessel", null),
            Row("build_multiarch_pipeline", Stays, "Build multi-arch images in the release pipeline", null),
            Row("build_startup_migrations", Stays, "Run migrations on startup", null),
            Row("build_push_tokens", Stays, "Rotate the push tokens", null),
            Row("build_dockerfile_mention", Stays, "Read the port from the Dockerfile when none is set", null),
            Row("build_deploy_errors", Stays, "Deploy errors are not shown", null),
            Row("build_test_docs", Stays, "Add tests and docs for the exporter class and implement tabs", null),
            Row("build_plain", Stays, "Refactor the scheduler", null),
            Row("build_vague", Stays, "Images", null),
            Row("build_empty", Stays, "", null),
            Row("build_test_sources", Stays, "Add tests for the parser", "Fix the parser class so that it accepts tabs."),
            Row("build_docs_wrong_paths", Stays, "Update the README", null, null, "src/Armada.Core/Services/Readme.cs"),
            // More of the ways people write the clear cases.
            Row("script_backticks", "operate.script", "Run `docker compose up -d` on the demo host", null),
            Row("script_relative", "operate.script", "Run ./build-all.sh v2.1.0", null),
            Row("deploy_host", "operate.deploy", "Deploy the Admiral to the demo host", null),
            Row("docs_path", "document.write", "Update docs/REST_API.md", null),
            Row("docs_typo", "document.write", "Fix a typo in the README", null),
            Row("coverage", "test.add", "Add test coverage for the vault", null),
            Row("research_investigate", "research.question", "Investigate which queue library we should use", null),
            Row("requirements_prd", "specify.requirements", "Write a PRD for billing", null),
            Row("plan_written", "plan.only", "Create an implementation plan for billing", null),
            Row("code_review_number", "judge.review", "Review PR #123", null),
            Row("release_package", "release.versioned", "Publish Armada.Client 2.1.0 to NuGet", null),

            // Sections that do not say what the work is, in the other forms people write them.
            Row("build_verify_markdown", Stays, "Add a retry button", "Add the button.\n\n## Verification\n1. Run build-all.sh v2.1.0\n2. Deploy v2.1.0 to staging\n\n**Out of scope**\nPush the images to the registry."),
            Row("build_verify_line", Stays, "Add a retry button", "Add the button.\nVerify: deploy v2.1.0 to staging and run smoke.sh."),
            Row("build_crlf", Stays, "Add a retry button", "Add the button.\r\n\r\nVERIFY\r\nDeploy v2.1.0 to staging.\r\n"),
            Row("clear_with_limits", "test.add", "Add unit tests for the parser", "Cover tabs.\n\nLIMITS\n- Do not change the parser class.\n- Fix the code in another mission."),
            Row("build_tests_and_fix", Stays, "Add regression tests for the login crash", "Fix the crash in the login handler."),
            Row("build_file_and_fix", Stays, "Pin the base image in the Dockerfile", "Pin it. Also fix the crash in the health check handler."),
            Row("build_case", Stays, "FIX THE CRASH WHEN BUILD-ALL.SH GETS NO TAG", null),
            Row("clear_case", "operate.script", "RUN BUILD-ALL.SH V2.1.0", null),
            Row("read_only_script", Stays, "Run build-all.sh v2.1.0", null, "Audit"),
            Row("read_only_tests", Stays, "Add unit tests for the parser", null, "Research"),

            // A server that is only the software itself, and what it should do, is no operation.
            Row("server_framework", Stays, "Upgrade the server to .NET 10", "Change TargetFramework in all csproj files to net10.0."),
            Row("server_accept", Stays, "Patch the server to accept HTTP/2", "Enable HTTP/2 in Kestrel."),
            Row("server_tls", Stays, "Start the server with TLS", null),
            Row("server_graceful", Stays, "Restart the server gracefully", "Finish running requests before the process exits."),
            Row("server_drain", Stays, "Drain nodes gracefully", null),
            Row("server_backoff", Stays, "Restart containers with backoff", null),
            Row("server_bare", Stays, "Restart the server", null),
            Row("server_production_framework", Stays, "Upgrade the production server to .NET 10", null),
            Row("server_production_accept", Stays, "Patch the production server to accept HTTP/2", null),
            Row("server_production_mode", Stays, "Start the server in production mode", null),
            Row("server_production_backoff", Stays, "Restart the containers in production with backoff", null),
            Row("server_production_output", Stays, "Stop the debug output in production", null),
            Row("server_production", "operate.server", "Restart the production server", null),
            Row("server_named_host", "operate.server", "Reboot the server web-01", null),
            Row("server_restore", "operate.server", "Restore the production database from the backup of Tuesday", null),
            Row("server_upgrade", "operate.server", "Upgrade the staging host to Ubuntu 24.04", null),
            Row("server_admiral", "operate.server", "Restart the Admiral on the demo host", null),

            // The same for scripts, images and deployments.
            Row("script_sandbox", Stays, "Run setup.sh in a sandbox", null),
            Row("script_as_captain", Stays, "Run setup.sh as the captain", null),
            Row("script_post_land", Stays, "Run the post-land script", null),
            Row("script_setup", Stays, "Run the setup script", "Docks ignore it today."),
            Row("script_setup_file", Stays, "Run setup.sh", "Docks ignore it today."),
            Row("script_timeout", Stays, "Run setup.sh with a timeout", null),
            Row("script_background", Stays, "Run setup.sh in the background", null),
            Row("script_host_sandbox", Stays, "Run setup.sh on the build host in a sandbox", null),
            Row("script_compose_docks", Stays, "Run docker compose in docks", null),
            Row("images_commit", Stays, "Tag the images with the commit", "The build script always uses latest. Pass the commit as a tag."),
            Row("images_commit_only", Stays, "Tag the images with the commit", null),
            Row("images_memory", Stays, "Release the images from memory", null),
            Row("images_progress", Stays, "Push the docker images with a progress bar", null),
            Row("images_chunks", Stays, "Push the image layers to the registry in chunks", null),
            Row("images_lazy", Stays, "Pull the image from the registry lazily", null),
            Row("images_digest", Stays, "Push the image digest to the registry record", null),
            Row("images_plain", "operate.images", "Build and push the images", null),
            Row("deploy_transaction", Stays, "Roll back the transaction on the server", null),
            Row("deploy_protocol", Stays, "Roll out TLS 1.3", null),
            Row("deploy_zero_downtime", Stays, "Deploy to production with zero downtime", null),
            Row("deploy_cluster", "operate.deploy", "Deploy v2.1.0 to the cluster", null),
            Row("files_port", Stays, "Set the port from the Dockerfile", null),
            Row("files_wizard", Stays, "Add a Dockerfile to the setup wizard", null),
            Row("files_disk", Stays, "Write the Dockerfile to disk", null),

            // Features about documents.
            Row("docs_support", Stays, "Add support for release notes", "Let the operator type notes for a release."),
            Row("docs_edit_dashboard", Stays, "Edit guides in the dashboard", "Let an operator edit a guide in place."),
            Row("docs_tutorial_dashboard", Stays, "Add a tutorial to the dashboard", "A five step overlay."),
            Row("docs_guide_wizard", Stays, "Add a guide to the setup wizard", null),
            Row("docs_changelog_database", Stays, "Write the changelog to the database", null),
            Row("docs_tui", Stays, "Add release notes to the TUI", null),
            Row("docs_sidebar", Stays, "Add the docs to the sidebar", null),
            Row("docs_disk", Stays, "Write the release notes to disk", null),
            Row("docs_record", Stays, "Add release notes to the voyage record", null),
            Row("docs_cache", Stays, "Add caching of the docs", null),
            Row("docs_from_commits", Stays, "Update the changelog from the commits", null),
            Row("docs_after_landing", Stays, "Update the changelog after landing", null),
            Row("docs_brief_feature", Stays, "Add release notes", "Let the operator type notes for a release."),
            Row("docs_for_dashboard", "document.write", "Write a guide for the dashboard", null),
            Row("docs_example", "document.write", "Add an example to the README", null),
            Row("docs_clauses", "document.write", "Update the README", "Add the new endpoints to the README and fix the typos."),
            Row("docs_dashboard_how", "document.write", "Document how to dispatch in the dashboard", null),

            // One sentence that changes code and also does what the title says.
            Row("sentence_tests", Stays, "Add regression tests for the login crash", "Fix the crash in the login handler and add a test that covers it."),
            Row("sentence_tests_reversed", Stays, "Add regression tests for the login crash", "Add a test that covers it and fix the crash in the login handler."),
            Row("sentence_tests_one_clause", Stays, "Add regression tests for the login crash", "Fix the crash in the login handler with a test."),
            Row("sentence_edge_cases", Stays, "Add unit tests for the parser", "Fix the edge cases in the parser."),
            Row("sentence_files", Stays, "Update the Dockerfile", "Change src/Program.cs to read PORT and set it in the Dockerfile."),
            Row("sentence_files_code", Stays, "Update the Dockerfile", "Change the server code to read PORT as the Dockerfile sets it."),
            Row("sentence_docs", Stays, "Update the README", "Implement the --json flag in the CLI and add an example to the README."),
            Row("sentence_docs_flag", Stays, "Update the README", "Add a --json flag to the export command with an example in the README."),
            Row("sentence_docs_fix", Stays, "Update the README", "Fix the login redirect described in the README."),
            Row("sentence_lint", Stays, "Fix lint errors", "Refactor the parser class to remove the warnings."),
            Row("sentence_lint_rule", Stays, "Fix lint errors", "Add a lint rule class for tuples."),
            Row("sentence_not_first", Stays, "Add regression tests for the login crash", "The handler throws on an empty name, fix it and add a test."),
            Row("sentence_obliged", Stays, "Add unit tests for the parser", "We also need to fix the null check in the handler."),
            Row("sentence_within", Stays, "Add unit tests for the parser", "In src/Parser.cs, change the tab check and add a test."),
            Row("sentence_files_reads", Stays, "Pin the base image in the Dockerfile", "Read the version from a variable in the server and set it in the Dockerfile."),
            Row("own_tests_within", "test.add", "Add unit tests for the parser", "In src/Test.Shared/ParserSuite.cs, add a case for tabs."),
            Row("own_tests", "test.add", "Add unit tests for the parser", "Add a case for the empty class and update the fixtures. Fix the flaky test of the parser."),
            Row("own_files", "operate.files", "Update the Dockerfile", "Change the build command in the Dockerfile and pin the base image."),
            Row("own_files_fix", "operate.files", "Update the Dockerfile", "Fix the health check in the Dockerfile."),
            Row("own_lint", "lint.fix", "Fix lint errors", "Fix the warnings in src/Armada.Core/Constants.cs."),
            Row("own_docs", "document.write", "Update the README", "Rewrite the intro of the README. Update the API section."),
            Row("lint_tool", Stays, "Fix the linter", null),
            Row("lint_before", Stays, "Lint the code before landing", null),
            Row("security_on_push", Stays, "Scan the code for secrets on push", null),
            Row("tests_gate", Stays, "Add smoke tests to the landing gate", null),

            // Further wordings: features that sound like another duty, briefs that add a fix, and briefs that add nothing.
            Row("qa_server_tray", Stays, "Restart the Admiral from the tray menu", null),
            Row("qa_server_uninstall", Stays, "Stop the Harbor service on uninstall", null),
            Row("qa_server_seed", Stays, "Provision a staging environment for new tenants", null),
            Row("qa_server_dependencies", Stays, "Upgrade production dependencies to React 19", null),
            Row("qa_server_tenants", Stays, "Scale production to multiple tenants", null),
            Row("qa_deploy_page", Stays, "Deploy v2 of the settings page", null),
            Row("qa_deploy_captains", Stays, "Deploy captains to the demo host", null),
            Row("qa_images_on_landing", Stays, "Push the image to the registry when a mission lands", null),
            Row("qa_script_docks", Stays, "Run post-create.sh for new docks", null),
            Row("qa_script_dashboard", Stays, "Run helm upgrade from the dashboard", null),
            Row("qa_files_provider", Stays, "Add GitHub Actions as a CI provider", null),
            Row("qa_files_generator", Stays, "Add a Dockerfile generator", null),
            Row("qa_docs_retry", Stays, "Add manual retry", null),
            Row("qa_docs_incidents", Stays, "Create runbooks from incidents", null),
            Row("qa_docs_editing", Stays, "Add release notes editing", null),
            Row("qa_security_stage", Stays, "Run a security review after each landing", null),
            Row("qa_research_chat", Stays, "Research mode for chat", null),
            Row("qa_triage_model", Stays, "Triage incoming email with a model", null),
            Row("qa_brief_lint_strict", Stays, "Fix lint errors", "Enable strict mode and fix what it reports."),
            Row("qa_brief_triage_fix", Stays, "Triage the open bugs", "Fix the easy ones."),
            Row("qa_brief_research_integrate", Stays, "Compare the options for sending email", "Pick one and integrate it."),
            Row("qa_brief_security_fix", Stays, "Security review of the login flow", "Review it and fix what you find."),
            Row("qa_brief_requirements_page", Stays, "Write the requirements for team billing", "Then implement the billing page."),
            Row("qa_mixed_script", "mixed.build_operate", "Run build-all.sh v2.1.0", "Make the server listen on port 80 first."),
            Row("qa_security_report", "security.review", "Security review of the login flow", "Record every finding. Do not change code."),
            Row("qa_research_report", "research.question", "Which vector database fits our size?", "Compare cost and write a report."),
            Row("qa_script_variable", "operate.script", "Run build-all.sh v2.1.0", "Set TAG to v2.1.0 first.")
        };

        /// <summary>
        /// Build the descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = _Cases.Select(row => new TestCaseDescriptor(SuiteId, row[0]!, (row[1]!.Length == 0 ? "Stays: " : row[1] + ": ") + row[2], _ =>
            {
                MissionModeEnum mode = row[4] == null ? MissionModeEnum.Implementation : Enum.Parse<MissionModeEnum>(row[4]!);
                WorkClassification? found = WorkClassifier.Classify(row[2], row[3], mode, row[5]?.Split(';'));
                AssertEqual(row[1]!, found?.RuleId ?? Stays, row[2] + " -> " + (found?.RuleId ?? "stays"));
                return Task.CompletedTask;
            }, tags: new List<string> { row[1]!.Length == 0 ? TestTags.Negative : TestTags.Positive })).ToList();
            cases.Add(new TestCaseDescriptor(SuiteId, "table_size", "The table holds the four real dispatches and at least 60 cases", _ =>
            {
                AssertTrue(_Cases.Length >= 60, "at least 60, found " + _Cases.Length);
                AssertEqual(4, _Cases.Count(c => c[0]!.StartsWith("real_", StringComparison.Ordinal)), "real");
                AssertTrue(_Cases.Count(c => c[1]!.Length == 0) >= 30, "misleading ones");
                return Task.CompletedTask;
            }, tags: new List<string> { TestTags.Positive }));
            cases.Add(new TestCaseDescriptor(SuiteId, "long_text", "A very long title and brief are read in bounded time and never throw", _ =>
            {
                string filler = String.Concat(Enumerable.Repeat("run the and then: ,; ", 20000));
                System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
                WorkClassifier.Classify(filler, filler, MissionModeEnum.Implementation, null);
                WorkClassifier.Classify("Images", new string('#', 50000) + "\n" + filler, MissionModeEnum.Implementation, new[] { "", "/", "..", "a\\b" });
                AssertTrue(watch.Elapsed < TimeSpan.FromSeconds(10), "took " + watch.Elapsed);
                return Task.CompletedTask;
            }, tags: new List<string> { TestTags.Negative }));
            return new TestSuiteDescriptor(SuiteId, "Dispatch routing rules", cases);
        }

        private static string?[] Row(string id, string rule, string title, string? brief, string? mode = null, string? paths = null)
        {
            return new string?[] { id, rule, title, brief, mode, paths };
        }
    }
}
