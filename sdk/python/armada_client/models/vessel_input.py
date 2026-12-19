from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.branch_cleanup_policy_enum import BranchCleanupPolicyEnum
from ..models.landing_mode_enum import LandingModeEnum
from ..models.release_publisher_enum import ReleasePublisherEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.worker_envelope_input import WorkerEnvelopeInput


T = TypeVar("T", bound="VesselInput")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "UserId",
    "FleetId",
    "Name",
    "RepoUrl",
    "LocalPath",
    "WorkingDirectory",
    "PreferredHarborId",
    "RequiredCapabilities",
    "HasGitHubTokenOverride",
    "gitHubTokenOverride",
    "DefaultBranch",
    "ProjectContext",
    "StyleGuide",
    "EnableModelContext",
    "ModelContext",
    "LandingMode",
    "BranchCleanupPolicy",
    "MaxParallelVoyages",
    "MaxParallelMissionsPerVoyage",
    "RequirePassingChecksToLand",
    "ProtectedBranchPatterns",
    "SecretScanEnabled",
    "ProtectedPathPatterns",
    "PrivateIdentifierDenylist",
    "AutoLandEnabled",
    "AutoLandMaxFiles",
    "AutoLandMaxLines",
    "AutoLandPathAllowGlobs",
    "AutoLandPathDenyGlobs",
    "DefinitionOfDoneEnabled",
    "DefinitionOfDoneBuildCommand",
    "DefinitionOfDoneTestCommand",
    "TestCommand",
    "LintCommand",
    "AuditCommand",
    "WorkerEnvelope",
    "BlackBoxRetentionDays",
    "SerializeOverlappingMissions",
    "DefinitionOfDoneTimeoutSeconds",
    "ReleaseBranchPrefix",
    "HotfixBranchPrefix",
    "RequirePullRequestForProtectedBranches",
    "RequireMergeQueueForReleaseBranches",
    "ReleasePublisher",
    "ReleaseWorkflow",
    "ReleaseTagPattern",
    "DefaultPipelineId",
    "Active",
    "CreatedUtc",
    "LastUpdateUtc",
)


@_attrs_define
class VesselInput:
    """
    Attributes:
        id (str | Unset):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        fleet_id (None | str | Unset):
        name (str | Unset):
        repo_url (None | str | Unset):
        local_path (None | str | Unset):
        working_directory (None | str | Unset):
        preferred_harbor_id (None | str | Unset):
        required_capabilities (None | str | Unset):
        has_git_hub_token_override (bool | Unset):
        git_hub_token_override (None | str | Unset):
        default_branch (str | Unset):
        project_context (None | str | Unset):
        style_guide (None | str | Unset):
        enable_model_context (bool | Unset):
        model_context (None | str | Unset):
        landing_mode (LandingModeEnum | None | Unset):
        branch_cleanup_policy (BranchCleanupPolicyEnum | None | Unset):
        max_parallel_voyages (int | Unset):
        max_parallel_missions_per_voyage (int | Unset):
        require_passing_checks_to_land (bool | Unset):
        protected_branch_patterns (list[str] | Unset):
        secret_scan_enabled (bool | Unset):
        protected_path_patterns (list[str] | Unset):
        private_identifier_denylist (list[str] | Unset):
        auto_land_enabled (bool | Unset):
        auto_land_max_files (int | Unset):
        auto_land_max_lines (int | Unset):
        auto_land_path_allow_globs (list[str] | Unset):
        auto_land_path_deny_globs (list[str] | Unset):
        definition_of_done_enabled (bool | Unset):
        definition_of_done_build_command (None | str | Unset):
        definition_of_done_test_command (None | str | Unset):
        test_command (None | str | Unset):
        lint_command (None | str | Unset):
        audit_command (None | str | Unset):
        worker_envelope (None | Unset | WorkerEnvelopeInput):
        black_box_retention_days (int | None | Unset):
        serialize_overlapping_missions (bool | Unset):
        definition_of_done_timeout_seconds (int | Unset):
        release_branch_prefix (str | Unset):
        hotfix_branch_prefix (str | Unset):
        require_pull_request_for_protected_branches (bool | Unset):
        require_merge_queue_for_release_branches (bool | Unset):
        release_publisher (ReleasePublisherEnum | Unset):
        release_workflow (None | str | Unset):
        release_tag_pattern (None | str | Unset):
        default_pipeline_id (None | str | Unset):
        active (bool | Unset):
        created_utc (datetime.datetime | Unset):
        last_update_utc (datetime.datetime | Unset):
    """

    id: str | Unset = UNSET
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    fleet_id: None | str | Unset = UNSET
    name: str | Unset = UNSET
    repo_url: None | str | Unset = UNSET
    local_path: None | str | Unset = UNSET
    working_directory: None | str | Unset = UNSET
    preferred_harbor_id: None | str | Unset = UNSET
    required_capabilities: None | str | Unset = UNSET
    has_git_hub_token_override: bool | Unset = UNSET
    git_hub_token_override: None | str | Unset = UNSET
    default_branch: str | Unset = UNSET
    project_context: None | str | Unset = UNSET
    style_guide: None | str | Unset = UNSET
    enable_model_context: bool | Unset = UNSET
    model_context: None | str | Unset = UNSET
    landing_mode: LandingModeEnum | None | Unset = UNSET
    branch_cleanup_policy: BranchCleanupPolicyEnum | None | Unset = UNSET
    max_parallel_voyages: int | Unset = UNSET
    max_parallel_missions_per_voyage: int | Unset = UNSET
    require_passing_checks_to_land: bool | Unset = UNSET
    protected_branch_patterns: list[str] | Unset = UNSET
    secret_scan_enabled: bool | Unset = UNSET
    protected_path_patterns: list[str] | Unset = UNSET
    private_identifier_denylist: list[str] | Unset = UNSET
    auto_land_enabled: bool | Unset = UNSET
    auto_land_max_files: int | Unset = UNSET
    auto_land_max_lines: int | Unset = UNSET
    auto_land_path_allow_globs: list[str] | Unset = UNSET
    auto_land_path_deny_globs: list[str] | Unset = UNSET
    definition_of_done_enabled: bool | Unset = UNSET
    definition_of_done_build_command: None | str | Unset = UNSET
    definition_of_done_test_command: None | str | Unset = UNSET
    test_command: None | str | Unset = UNSET
    lint_command: None | str | Unset = UNSET
    audit_command: None | str | Unset = UNSET
    worker_envelope: None | Unset | WorkerEnvelopeInput = UNSET
    black_box_retention_days: int | None | Unset = UNSET
    serialize_overlapping_missions: bool | Unset = UNSET
    definition_of_done_timeout_seconds: int | Unset = UNSET
    release_branch_prefix: str | Unset = UNSET
    hotfix_branch_prefix: str | Unset = UNSET
    require_pull_request_for_protected_branches: bool | Unset = UNSET
    require_merge_queue_for_release_branches: bool | Unset = UNSET
    release_publisher: ReleasePublisherEnum | Unset = UNSET
    release_workflow: None | str | Unset = UNSET
    release_tag_pattern: None | str | Unset = UNSET
    default_pipeline_id: None | str | Unset = UNSET
    active: bool | Unset = UNSET
    created_utc: datetime.datetime | Unset = UNSET
    last_update_utc: datetime.datetime | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.worker_envelope_input import WorkerEnvelopeInput  # noqa: PLC0415

        id = self.id

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        fleet_id: None | str | Unset
        if isinstance(self.fleet_id, Unset):
            fleet_id = UNSET
        else:
            fleet_id = self.fleet_id

        name = self.name

        repo_url: None | str | Unset
        if isinstance(self.repo_url, Unset):
            repo_url = UNSET
        else:
            repo_url = self.repo_url

        local_path: None | str | Unset
        if isinstance(self.local_path, Unset):
            local_path = UNSET
        else:
            local_path = self.local_path

        working_directory: None | str | Unset
        if isinstance(self.working_directory, Unset):
            working_directory = UNSET
        else:
            working_directory = self.working_directory

        preferred_harbor_id: None | str | Unset
        if isinstance(self.preferred_harbor_id, Unset):
            preferred_harbor_id = UNSET
        else:
            preferred_harbor_id = self.preferred_harbor_id

        required_capabilities: None | str | Unset
        if isinstance(self.required_capabilities, Unset):
            required_capabilities = UNSET
        else:
            required_capabilities = self.required_capabilities

        has_git_hub_token_override = self.has_git_hub_token_override

        git_hub_token_override: None | str | Unset
        if isinstance(self.git_hub_token_override, Unset):
            git_hub_token_override = UNSET
        else:
            git_hub_token_override = self.git_hub_token_override

        default_branch = self.default_branch

        project_context: None | str | Unset
        if isinstance(self.project_context, Unset):
            project_context = UNSET
        else:
            project_context = self.project_context

        style_guide: None | str | Unset
        if isinstance(self.style_guide, Unset):
            style_guide = UNSET
        else:
            style_guide = self.style_guide

        enable_model_context = self.enable_model_context

        model_context: None | str | Unset
        if isinstance(self.model_context, Unset):
            model_context = UNSET
        else:
            model_context = self.model_context

        landing_mode: None | str | Unset
        if isinstance(self.landing_mode, Unset):
            landing_mode = UNSET
        elif isinstance(self.landing_mode, LandingModeEnum):
            landing_mode = self.landing_mode.value
        else:
            landing_mode = self.landing_mode

        branch_cleanup_policy: None | str | Unset
        if isinstance(self.branch_cleanup_policy, Unset):
            branch_cleanup_policy = UNSET
        elif isinstance(self.branch_cleanup_policy, BranchCleanupPolicyEnum):
            branch_cleanup_policy = self.branch_cleanup_policy.value
        else:
            branch_cleanup_policy = self.branch_cleanup_policy

        max_parallel_voyages = self.max_parallel_voyages

        max_parallel_missions_per_voyage = self.max_parallel_missions_per_voyage

        require_passing_checks_to_land = self.require_passing_checks_to_land

        protected_branch_patterns: list[str] | Unset = UNSET
        if not isinstance(self.protected_branch_patterns, Unset):
            protected_branch_patterns = self.protected_branch_patterns

        secret_scan_enabled = self.secret_scan_enabled

        protected_path_patterns: list[str] | Unset = UNSET
        if not isinstance(self.protected_path_patterns, Unset):
            protected_path_patterns = self.protected_path_patterns

        private_identifier_denylist: list[str] | Unset = UNSET
        if not isinstance(self.private_identifier_denylist, Unset):
            private_identifier_denylist = self.private_identifier_denylist

        auto_land_enabled = self.auto_land_enabled

        auto_land_max_files = self.auto_land_max_files

        auto_land_max_lines = self.auto_land_max_lines

        auto_land_path_allow_globs: list[str] | Unset = UNSET
        if not isinstance(self.auto_land_path_allow_globs, Unset):
            auto_land_path_allow_globs = self.auto_land_path_allow_globs

        auto_land_path_deny_globs: list[str] | Unset = UNSET
        if not isinstance(self.auto_land_path_deny_globs, Unset):
            auto_land_path_deny_globs = self.auto_land_path_deny_globs

        definition_of_done_enabled = self.definition_of_done_enabled

        definition_of_done_build_command: None | str | Unset
        if isinstance(self.definition_of_done_build_command, Unset):
            definition_of_done_build_command = UNSET
        else:
            definition_of_done_build_command = self.definition_of_done_build_command

        definition_of_done_test_command: None | str | Unset
        if isinstance(self.definition_of_done_test_command, Unset):
            definition_of_done_test_command = UNSET
        else:
            definition_of_done_test_command = self.definition_of_done_test_command

        test_command: None | str | Unset
        if isinstance(self.test_command, Unset):
            test_command = UNSET
        else:
            test_command = self.test_command

        lint_command: None | str | Unset
        if isinstance(self.lint_command, Unset):
            lint_command = UNSET
        else:
            lint_command = self.lint_command

        audit_command: None | str | Unset
        if isinstance(self.audit_command, Unset):
            audit_command = UNSET
        else:
            audit_command = self.audit_command

        worker_envelope: dict[str, Any] | None | Unset
        if isinstance(self.worker_envelope, Unset):
            worker_envelope = UNSET
        elif isinstance(self.worker_envelope, WorkerEnvelopeInput):
            worker_envelope = self.worker_envelope.to_dict()
        else:
            worker_envelope = self.worker_envelope

        black_box_retention_days: int | None | Unset
        if isinstance(self.black_box_retention_days, Unset):
            black_box_retention_days = UNSET
        else:
            black_box_retention_days = self.black_box_retention_days

        serialize_overlapping_missions = self.serialize_overlapping_missions

        definition_of_done_timeout_seconds = self.definition_of_done_timeout_seconds

        release_branch_prefix = self.release_branch_prefix

        hotfix_branch_prefix = self.hotfix_branch_prefix

        require_pull_request_for_protected_branches = self.require_pull_request_for_protected_branches

        require_merge_queue_for_release_branches = self.require_merge_queue_for_release_branches

        release_publisher: str | Unset = UNSET
        if not isinstance(self.release_publisher, Unset):
            release_publisher = self.release_publisher.value

        release_workflow: None | str | Unset
        if isinstance(self.release_workflow, Unset):
            release_workflow = UNSET
        else:
            release_workflow = self.release_workflow

        release_tag_pattern: None | str | Unset
        if isinstance(self.release_tag_pattern, Unset):
            release_tag_pattern = UNSET
        else:
            release_tag_pattern = self.release_tag_pattern

        default_pipeline_id: None | str | Unset
        if isinstance(self.default_pipeline_id, Unset):
            default_pipeline_id = UNSET
        else:
            default_pipeline_id = self.default_pipeline_id

        active = self.active

        created_utc: str | Unset = UNSET
        if not isinstance(self.created_utc, Unset):
            created_utc = utc_text(self.created_utc)

        last_update_utc: str | Unset = UNSET
        if not isinstance(self.last_update_utc, Unset):
            last_update_utc = utc_text(self.last_update_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if id is not UNSET:
            field_dict["Id"] = id
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if fleet_id is not UNSET:
            field_dict["FleetId"] = fleet_id
        if name is not UNSET:
            field_dict["Name"] = name
        if repo_url is not UNSET:
            field_dict["RepoUrl"] = repo_url
        if local_path is not UNSET:
            field_dict["LocalPath"] = local_path
        if working_directory is not UNSET:
            field_dict["WorkingDirectory"] = working_directory
        if preferred_harbor_id is not UNSET:
            field_dict["PreferredHarborId"] = preferred_harbor_id
        if required_capabilities is not UNSET:
            field_dict["RequiredCapabilities"] = required_capabilities
        if has_git_hub_token_override is not UNSET:
            field_dict["HasGitHubTokenOverride"] = has_git_hub_token_override
        if git_hub_token_override is not UNSET:
            field_dict["gitHubTokenOverride"] = git_hub_token_override
        if default_branch is not UNSET:
            field_dict["DefaultBranch"] = default_branch
        if project_context is not UNSET:
            field_dict["ProjectContext"] = project_context
        if style_guide is not UNSET:
            field_dict["StyleGuide"] = style_guide
        if enable_model_context is not UNSET:
            field_dict["EnableModelContext"] = enable_model_context
        if model_context is not UNSET:
            field_dict["ModelContext"] = model_context
        if landing_mode is not UNSET:
            field_dict["LandingMode"] = landing_mode
        if branch_cleanup_policy is not UNSET:
            field_dict["BranchCleanupPolicy"] = branch_cleanup_policy
        if max_parallel_voyages is not UNSET:
            field_dict["MaxParallelVoyages"] = max_parallel_voyages
        if max_parallel_missions_per_voyage is not UNSET:
            field_dict["MaxParallelMissionsPerVoyage"] = max_parallel_missions_per_voyage
        if require_passing_checks_to_land is not UNSET:
            field_dict["RequirePassingChecksToLand"] = require_passing_checks_to_land
        if protected_branch_patterns is not UNSET:
            field_dict["ProtectedBranchPatterns"] = protected_branch_patterns
        if secret_scan_enabled is not UNSET:
            field_dict["SecretScanEnabled"] = secret_scan_enabled
        if protected_path_patterns is not UNSET:
            field_dict["ProtectedPathPatterns"] = protected_path_patterns
        if private_identifier_denylist is not UNSET:
            field_dict["PrivateIdentifierDenylist"] = private_identifier_denylist
        if auto_land_enabled is not UNSET:
            field_dict["AutoLandEnabled"] = auto_land_enabled
        if auto_land_max_files is not UNSET:
            field_dict["AutoLandMaxFiles"] = auto_land_max_files
        if auto_land_max_lines is not UNSET:
            field_dict["AutoLandMaxLines"] = auto_land_max_lines
        if auto_land_path_allow_globs is not UNSET:
            field_dict["AutoLandPathAllowGlobs"] = auto_land_path_allow_globs
        if auto_land_path_deny_globs is not UNSET:
            field_dict["AutoLandPathDenyGlobs"] = auto_land_path_deny_globs
        if definition_of_done_enabled is not UNSET:
            field_dict["DefinitionOfDoneEnabled"] = definition_of_done_enabled
        if definition_of_done_build_command is not UNSET:
            field_dict["DefinitionOfDoneBuildCommand"] = definition_of_done_build_command
        if definition_of_done_test_command is not UNSET:
            field_dict["DefinitionOfDoneTestCommand"] = definition_of_done_test_command
        if test_command is not UNSET:
            field_dict["TestCommand"] = test_command
        if lint_command is not UNSET:
            field_dict["LintCommand"] = lint_command
        if audit_command is not UNSET:
            field_dict["AuditCommand"] = audit_command
        if worker_envelope is not UNSET:
            field_dict["WorkerEnvelope"] = worker_envelope
        if black_box_retention_days is not UNSET:
            field_dict["BlackBoxRetentionDays"] = black_box_retention_days
        if serialize_overlapping_missions is not UNSET:
            field_dict["SerializeOverlappingMissions"] = serialize_overlapping_missions
        if definition_of_done_timeout_seconds is not UNSET:
            field_dict["DefinitionOfDoneTimeoutSeconds"] = definition_of_done_timeout_seconds
        if release_branch_prefix is not UNSET:
            field_dict["ReleaseBranchPrefix"] = release_branch_prefix
        if hotfix_branch_prefix is not UNSET:
            field_dict["HotfixBranchPrefix"] = hotfix_branch_prefix
        if require_pull_request_for_protected_branches is not UNSET:
            field_dict["RequirePullRequestForProtectedBranches"] = require_pull_request_for_protected_branches
        if require_merge_queue_for_release_branches is not UNSET:
            field_dict["RequireMergeQueueForReleaseBranches"] = require_merge_queue_for_release_branches
        if release_publisher is not UNSET:
            field_dict["ReleasePublisher"] = release_publisher
        if release_workflow is not UNSET:
            field_dict["ReleaseWorkflow"] = release_workflow
        if release_tag_pattern is not UNSET:
            field_dict["ReleaseTagPattern"] = release_tag_pattern
        if default_pipeline_id is not UNSET:
            field_dict["DefaultPipelineId"] = default_pipeline_id
        if active is not UNSET:
            field_dict["Active"] = active
        if created_utc is not UNSET:
            field_dict["CreatedUtc"] = created_utc
        if last_update_utc is not UNSET:
            field_dict["LastUpdateUtc"] = last_update_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.worker_envelope_input import WorkerEnvelopeInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id", UNSET)

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_fleet_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        fleet_id = _parse_fleet_id(d.pop("FleetId", UNSET))

        name = d.pop("Name", UNSET)

        def _parse_repo_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        repo_url = _parse_repo_url(d.pop("RepoUrl", UNSET))

        def _parse_local_path(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        local_path = _parse_local_path(d.pop("LocalPath", UNSET))

        def _parse_working_directory(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        working_directory = _parse_working_directory(d.pop("WorkingDirectory", UNSET))

        def _parse_preferred_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        preferred_harbor_id = _parse_preferred_harbor_id(d.pop("PreferredHarborId", UNSET))

        def _parse_required_capabilities(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        required_capabilities = _parse_required_capabilities(d.pop("RequiredCapabilities", UNSET))

        has_git_hub_token_override = d.pop("HasGitHubTokenOverride", UNSET)

        def _parse_git_hub_token_override(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        git_hub_token_override = _parse_git_hub_token_override(d.pop("gitHubTokenOverride", UNSET))

        default_branch = d.pop("DefaultBranch", UNSET)

        def _parse_project_context(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        project_context = _parse_project_context(d.pop("ProjectContext", UNSET))

        def _parse_style_guide(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        style_guide = _parse_style_guide(d.pop("StyleGuide", UNSET))

        enable_model_context = d.pop("EnableModelContext", UNSET)

        def _parse_model_context(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model_context = _parse_model_context(d.pop("ModelContext", UNSET))

        def _parse_landing_mode(data: object) -> LandingModeEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                landing_mode_type_0 = LandingModeEnum(data)

                return landing_mode_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(LandingModeEnum | None | Unset, data)

        landing_mode = _parse_landing_mode(d.pop("LandingMode", UNSET))

        def _parse_branch_cleanup_policy(data: object) -> BranchCleanupPolicyEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                branch_cleanup_policy_type_0 = BranchCleanupPolicyEnum(data)

                return branch_cleanup_policy_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BranchCleanupPolicyEnum | None | Unset, data)

        branch_cleanup_policy = _parse_branch_cleanup_policy(d.pop("BranchCleanupPolicy", UNSET))

        max_parallel_voyages = d.pop("MaxParallelVoyages", UNSET)

        max_parallel_missions_per_voyage = d.pop("MaxParallelMissionsPerVoyage", UNSET)

        require_passing_checks_to_land = d.pop("RequirePassingChecksToLand", UNSET)

        protected_branch_patterns = cast(list[str], d.pop("ProtectedBranchPatterns", UNSET))

        secret_scan_enabled = d.pop("SecretScanEnabled", UNSET)

        protected_path_patterns = cast(list[str], d.pop("ProtectedPathPatterns", UNSET))

        private_identifier_denylist = cast(list[str], d.pop("PrivateIdentifierDenylist", UNSET))

        auto_land_enabled = d.pop("AutoLandEnabled", UNSET)

        auto_land_max_files = d.pop("AutoLandMaxFiles", UNSET)

        auto_land_max_lines = d.pop("AutoLandMaxLines", UNSET)

        auto_land_path_allow_globs = cast(list[str], d.pop("AutoLandPathAllowGlobs", UNSET))

        auto_land_path_deny_globs = cast(list[str], d.pop("AutoLandPathDenyGlobs", UNSET))

        definition_of_done_enabled = d.pop("DefinitionOfDoneEnabled", UNSET)

        def _parse_definition_of_done_build_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        definition_of_done_build_command = _parse_definition_of_done_build_command(
            d.pop("DefinitionOfDoneBuildCommand", UNSET)
        )

        def _parse_definition_of_done_test_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        definition_of_done_test_command = _parse_definition_of_done_test_command(
            d.pop("DefinitionOfDoneTestCommand", UNSET)
        )

        def _parse_test_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        test_command = _parse_test_command(d.pop("TestCommand", UNSET))

        def _parse_lint_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lint_command = _parse_lint_command(d.pop("LintCommand", UNSET))

        def _parse_audit_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        audit_command = _parse_audit_command(d.pop("AuditCommand", UNSET))

        def _parse_worker_envelope(data: object) -> None | Unset | WorkerEnvelopeInput:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                worker_envelope_type_0 = WorkerEnvelopeInput.from_dict(data)

                return worker_envelope_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | WorkerEnvelopeInput, data)

        worker_envelope = _parse_worker_envelope(d.pop("WorkerEnvelope", UNSET))

        def _parse_black_box_retention_days(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        black_box_retention_days = _parse_black_box_retention_days(d.pop("BlackBoxRetentionDays", UNSET))

        serialize_overlapping_missions = d.pop("SerializeOverlappingMissions", UNSET)

        definition_of_done_timeout_seconds = d.pop("DefinitionOfDoneTimeoutSeconds", UNSET)

        release_branch_prefix = d.pop("ReleaseBranchPrefix", UNSET)

        hotfix_branch_prefix = d.pop("HotfixBranchPrefix", UNSET)

        require_pull_request_for_protected_branches = d.pop("RequirePullRequestForProtectedBranches", UNSET)

        require_merge_queue_for_release_branches = d.pop("RequireMergeQueueForReleaseBranches", UNSET)

        _release_publisher = d.pop("ReleasePublisher", UNSET)
        release_publisher: ReleasePublisherEnum | Unset
        if isinstance(_release_publisher, Unset):
            release_publisher = UNSET
        else:
            release_publisher = ReleasePublisherEnum(_release_publisher)

        def _parse_release_workflow(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        release_workflow = _parse_release_workflow(d.pop("ReleaseWorkflow", UNSET))

        def _parse_release_tag_pattern(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        release_tag_pattern = _parse_release_tag_pattern(d.pop("ReleaseTagPattern", UNSET))

        def _parse_default_pipeline_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        default_pipeline_id = _parse_default_pipeline_id(d.pop("DefaultPipelineId", UNSET))

        active = d.pop("Active", UNSET)

        _created_utc = d.pop("CreatedUtc", UNSET)
        created_utc: datetime.datetime | Unset
        if isinstance(_created_utc, Unset):
            created_utc = UNSET
        else:
            created_utc = datetime.datetime.fromisoformat(_created_utc)

        _last_update_utc = d.pop("LastUpdateUtc", UNSET)
        last_update_utc: datetime.datetime | Unset
        if isinstance(_last_update_utc, Unset):
            last_update_utc = UNSET
        else:
            last_update_utc = datetime.datetime.fromisoformat(_last_update_utc)

        vessel_input = cls(
            id=id,
            tenant_id=tenant_id,
            user_id=user_id,
            fleet_id=fleet_id,
            name=name,
            repo_url=repo_url,
            local_path=local_path,
            working_directory=working_directory,
            preferred_harbor_id=preferred_harbor_id,
            required_capabilities=required_capabilities,
            has_git_hub_token_override=has_git_hub_token_override,
            git_hub_token_override=git_hub_token_override,
            default_branch=default_branch,
            project_context=project_context,
            style_guide=style_guide,
            enable_model_context=enable_model_context,
            model_context=model_context,
            landing_mode=landing_mode,
            branch_cleanup_policy=branch_cleanup_policy,
            max_parallel_voyages=max_parallel_voyages,
            max_parallel_missions_per_voyage=max_parallel_missions_per_voyage,
            require_passing_checks_to_land=require_passing_checks_to_land,
            protected_branch_patterns=protected_branch_patterns,
            secret_scan_enabled=secret_scan_enabled,
            protected_path_patterns=protected_path_patterns,
            private_identifier_denylist=private_identifier_denylist,
            auto_land_enabled=auto_land_enabled,
            auto_land_max_files=auto_land_max_files,
            auto_land_max_lines=auto_land_max_lines,
            auto_land_path_allow_globs=auto_land_path_allow_globs,
            auto_land_path_deny_globs=auto_land_path_deny_globs,
            definition_of_done_enabled=definition_of_done_enabled,
            definition_of_done_build_command=definition_of_done_build_command,
            definition_of_done_test_command=definition_of_done_test_command,
            test_command=test_command,
            lint_command=lint_command,
            audit_command=audit_command,
            worker_envelope=worker_envelope,
            black_box_retention_days=black_box_retention_days,
            serialize_overlapping_missions=serialize_overlapping_missions,
            definition_of_done_timeout_seconds=definition_of_done_timeout_seconds,
            release_branch_prefix=release_branch_prefix,
            hotfix_branch_prefix=hotfix_branch_prefix,
            require_pull_request_for_protected_branches=require_pull_request_for_protected_branches,
            require_merge_queue_for_release_branches=require_merge_queue_for_release_branches,
            release_publisher=release_publisher,
            release_workflow=release_workflow,
            release_tag_pattern=release_tag_pattern,
            default_pipeline_id=default_pipeline_id,
            active=active,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
        )

        vessel_input.additional_properties = d
        return vessel_input

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
