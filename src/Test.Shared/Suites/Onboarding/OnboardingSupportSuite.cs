namespace Test.Shared.Suites.Onboarding
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Onboarding.Admiral;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.Models;
    using Armada.Onboarding.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Support cases: who sees which case, internal notes, reopening, attachments and staff actions.
    /// </summary>
    public sealed class OnboardingSupportSuite : IArmadaTestSuite
    {
        private const string _Suite = "Onboarding.Support";

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>Descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(OnboardingCases.Case(_Suite, "visibility_by_user_tenant_admin_and_staff", "Users see their cases, tenant admins the tenant's, staff all; internal notes stay with staff", TestTags.Positive, async h =>
            {
                SessionIssue admin = await h.SignUpAsync("admin@x.test", "Help Co").ConfigureAwait(false);
                h.Admiral.AddUser(admin.Session.TenantId!, "member@x.test", "member-pass-1", false);
                SessionIssue member = await h.Services.SignIn.LoginAsync(new LoginRequest { Email = "member@x.test", Password = "member-pass-1" }, "10.0.0.2").ConfigureAwait(false);
                SessionIssue stranger = await h.SignUpAsync("other@x.test", "Other Co").ConfigureAwait(false);
                PortalSession staff = new PortalSession { Kind = SessionKindEnum.Staff, Email = "staff@onboarding.test", StaffUserId = "stf_1" };

                SupportCase adminCase = await h.Services.Support.CreateAsync(admin.Session, Create("Admin question"), RequestActor.System).ConfigureAwait(false);
                SupportCase memberCase = await h.Services.Support.CreateAsync(member.Session, Create("Member question"), RequestActor.System).ConfigureAwait(false);
                AssertTrue(h.Outbox.Sent().Any(m => m.To == "support@onboarding.test" && m.Template == "support-staff"), "staff notified");

                AssertEqual(1, (await h.Services.Support.ListAsync(member.Session, null).ConfigureAwait(false)).Count, "member sees own");
                AssertEqual(2, (await h.Services.Support.ListAsync(admin.Session, null).ConfigureAwait(false)).Count, "admin sees tenant's");
                AssertEqual(0, (await h.Services.Support.ListAsync(stranger.Session, null).ConfigureAwait(false)).Count, "other tenant sees none");
                AssertEqual(2, (await h.Services.Support.ListAsync(staff, null).ConfigureAwait(false)).Count, "staff sees all");
                await OnboardingCases.ExpectStatusAsync(404, () => h.Services.Support.GetAsync(member.Session, adminCase.Id), "member cannot read admin's case").ConfigureAwait(false);
                await OnboardingCases.ExpectStatusAsync(404, () => h.Services.Support.GetAsync(stranger.Session, memberCase.Id), "stranger cannot read").ConfigureAwait(false);

                await h.Services.Support.AddMessageAsync(staff, memberCase.Id, new SupportMessageRequest { Body = "Customer seems confused", Internal = true }, RequestActor.System).ConfigureAwait(false);
                await h.Services.Support.AddMessageAsync(staff, memberCase.Id, new SupportMessageRequest { Body = "Try restarting Harbor." }, RequestActor.System).ConfigureAwait(false);
                AssertTrue(h.Outbox.Sent().Any(m => m.To == "member@x.test" && m.Template == "support-reply"), "customer told of the reply");
                SupportCase seenByMember = await h.Services.Support.GetAsync(member.Session, memberCase.Id).ConfigureAwait(false);
                AssertEqual(1, seenByMember.Messages!.Count, "internal note hidden");
                AssertFalse(seenByMember.Messages.Any(m => m.Internal), "no internal messages");
                AssertFalse(Armada.Onboarding.OnboardingJson.Serialize(seenByMember).Contains("Internal", StringComparison.Ordinal), "Internal never in a customer's JSON");
                AssertEqual("Member question details", seenByMember.Description, "description in detail");
                SupportCase seenByStaff = await h.Services.Support.GetAsync(staff, memberCase.Id).ConfigureAwait(false);
                AssertEqual(2, seenByStaff.Messages!.Count, "staff see the note");
                AssertEqual(SupportCaseStatusEnum.WaitingOnCustomer, seenByStaff.Status, "waiting on customer");

                SupportMessage forged = await h.Services.Support.AddMessageAsync(member.Session, memberCase.Id, new SupportMessageRequest { Body = "Sneaky", Internal = true }, RequestActor.System).ConfigureAwait(false);
                AssertFalse(forged.Internal, "customers cannot write internal notes");
            }, configure: s => s.SignupMode = SignupModeEnum.Open));

            cases.Add(OnboardingCases.Case(_Suite, "reply_reopens_closed_case_and_attachments_are_limited", "A reply reopens a closed case; attachments over the limit are refused", TestTags.Negative, async h =>
            {
                SessionIssue user = await h.SignUpAsync("att@x.test", "Attach Co").ConfigureAwait(false);
                SupportCase created = await h.Services.Support.CreateAsync(user.Session, Create("Logs"), RequestActor.System).ConfigureAwait(false);
                await h.Services.Support.CloseAsync(user.Session, created.Id, RequestActor.System).ConfigureAwait(false);
                await h.Services.Support.AddMessageAsync(user.Session, created.Id, new SupportMessageRequest { Body = "Still broken" }, RequestActor.System).ConfigureAwait(false);
                SupportCase reopened = await h.Services.Support.GetAsync(user.Session, created.Id).ConfigureAwait(false);
                AssertEqual(SupportCaseStatusEnum.WaitingOnSupport, reopened.Status, "reopened");

                byte[] small = new byte[] { 1, 2, 3, 4 };
                SupportAttachment attachment = await h.Services.Support.AttachAsync(user.Session, created.Id, new AttachmentUploadRequest { FileName = "../../etc/passwd", DataBase64 = Convert.ToBase64String(small) }, RequestActor.System).ConfigureAwait(false);
                AssertEqual("passwd", attachment.FileName, "path stripped");
                SupportAttachment read = await h.Services.Support.ReadAttachmentAsync(user.Session, created.Id, attachment.Id).ConfigureAwait(false);
                AssertEqual(4, read.Data!.Length, "stored in the database");
                await OnboardingCases.ExpectStatusAsync(400, () => h.Services.Support.AttachAsync(user.Session, created.Id, new AttachmentUploadRequest { FileName = "big.bin", DataBase64 = Convert.ToBase64String(new byte[2048]) }, RequestActor.System), "over the limit").ConfigureAwait(false);
                await OnboardingCases.ExpectStatusAsync(400, () => h.Services.Support.AttachAsync(user.Session, created.Id, new AttachmentUploadRequest { FileName = "bad.bin", DataBase64 = "not base64!" }, RequestActor.System), "bad base64").ConfigureAwait(false);
            }, configure: s => { s.SignupMode = SignupModeEnum.Open; s.AttachmentMaxBytes = 1024; }));

            cases.Add(OnboardingCases.Case(_Suite, "diagnostics_are_attached_only_when_asked", "Diagnostics are attached only when the person asks", TestTags.Positive, async h =>
            {
                SessionIssue user = await h.SignUpAsync("diag@x.test", "Diag Co").ConfigureAwait(false);
                SupportCaseCreateRequest without = Create("No diagnostics");
                SupportCase plain = await h.Services.Support.CreateAsync(user.Session, without, RequestActor.System).ConfigureAwait(false);
                AssertNull(plain.Diagnostics, "none");
                SupportCaseCreateRequest with = Create("With diagnostics");
                with.IncludeDiagnostics = true;
                SupportCase rich = await h.Services.Support.CreateAsync(user.Session, with, RequestActor.System).ConfigureAwait(false);
                AssertContains("msn_failed1", rich.Diagnostics ?? "", "failed missions");
                AssertContains("1.8.0", rich.Diagnostics ?? "", "Admiral version");
            }, configure: s => s.SignupMode = SignupModeEnum.Open));

            return new TestSuiteDescriptor(suiteId: _Suite, displayName: "Onboarding Support", cases: cases);
        }

        private static SupportCaseCreateRequest Create(string subject)
        {
            return new SupportCaseCreateRequest { Category = SupportCaseCategoryEnum.Harbor, Subject = subject, Description = subject + " details" };
        }
    }
}
