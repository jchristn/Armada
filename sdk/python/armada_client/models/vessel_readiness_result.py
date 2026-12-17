from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.check_run_type_enum import CheckRunTypeEnum
from ..models.vessel_checkout_error_code_enum import VesselCheckoutErrorCodeEnum
from ..models.workflow_profile_scope_enum import WorkflowProfileScopeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.vessel_deployment_metadata import VesselDeploymentMetadata
    from ..models.vessel_readiness_issue import VesselReadinessIssue
    from ..models.vessel_setup_checklist_item import VesselSetupChecklistItem
    from ..models.vessel_toolchain_probe import VesselToolchainProbe


T = TypeVar("T", bound="VesselReadinessResult")

_WIRE_NAMES = camel_names(
    "VesselId",
    "HasWorkingDirectory",
    "HasRepositoryContext",
    "AvailableCheckTypes",
    "DetectedToolchains",
    "ToolchainProbes",
    "DeploymentEnvironments",
    "DeploymentMetadata",
    "SetupChecklist",
    "Issues",
    "SetupChecklistSatisfiedCount",
    "SetupChecklistTotalCount",
    "IssueCount",
    "ErrorCount",
    "WarningCount",
    "IsReady",
    "CheckoutPath",
    "HarborId",
    "HarborName",
    "CheckoutErrorCode",
    "WorkflowProfileId",
    "WorkflowProfileName",
    "WorkflowProfileScope",
    "RequestedCheckType",
    "RequestedEnvironmentName",
    "CurrentBranch",
    "HasUncommittedChanges",
    "IsDetachedHead",
    "CommitsAhead",
    "CommitsBehind",
)


@_attrs_define
class VesselReadinessResult:
    """
    Attributes:
        vessel_id (str):
        has_working_directory (bool):
        has_repository_context (bool):
        available_check_types (list[str]):
        detected_toolchains (list[str]):
        toolchain_probes (list[VesselToolchainProbe]):
        deployment_environments (list[str]):
        deployment_metadata (VesselDeploymentMetadata):
        setup_checklist (list[VesselSetupChecklistItem]):
        issues (list[VesselReadinessIssue]):
        setup_checklist_satisfied_count (int):
        setup_checklist_total_count (int):
        issue_count (int):
        error_count (int):
        warning_count (int):
        is_ready (bool):
        checkout_path (None | str | Unset):
        harbor_id (None | str | Unset):
        harbor_name (None | str | Unset):
        checkout_error_code (None | Unset | VesselCheckoutErrorCodeEnum):
        workflow_profile_id (None | str | Unset):
        workflow_profile_name (None | str | Unset):
        workflow_profile_scope (None | Unset | WorkflowProfileScopeEnum):
        requested_check_type (CheckRunTypeEnum | None | Unset):
        requested_environment_name (None | str | Unset):
        current_branch (None | str | Unset):
        has_uncommitted_changes (bool | None | Unset):
        is_detached_head (bool | None | Unset):
        commits_ahead (int | None | Unset):
        commits_behind (int | None | Unset):
    """

    vessel_id: str
    has_working_directory: bool
    has_repository_context: bool
    available_check_types: list[str]
    detected_toolchains: list[str]
    toolchain_probes: list[VesselToolchainProbe]
    deployment_environments: list[str]
    deployment_metadata: VesselDeploymentMetadata
    setup_checklist: list[VesselSetupChecklistItem]
    issues: list[VesselReadinessIssue]
    setup_checklist_satisfied_count: int
    setup_checklist_total_count: int
    issue_count: int
    error_count: int
    warning_count: int
    is_ready: bool
    checkout_path: None | str | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    harbor_name: None | str | Unset = UNSET
    checkout_error_code: None | Unset | VesselCheckoutErrorCodeEnum = UNSET
    workflow_profile_id: None | str | Unset = UNSET
    workflow_profile_name: None | str | Unset = UNSET
    workflow_profile_scope: None | Unset | WorkflowProfileScopeEnum = UNSET
    requested_check_type: CheckRunTypeEnum | None | Unset = UNSET
    requested_environment_name: None | str | Unset = UNSET
    current_branch: None | str | Unset = UNSET
    has_uncommitted_changes: bool | None | Unset = UNSET
    is_detached_head: bool | None | Unset = UNSET
    commits_ahead: int | None | Unset = UNSET
    commits_behind: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        vessel_id = self.vessel_id

        has_working_directory = self.has_working_directory

        has_repository_context = self.has_repository_context

        available_check_types = self.available_check_types

        detected_toolchains = self.detected_toolchains

        toolchain_probes = []
        for toolchain_probes_item_data in self.toolchain_probes:
            toolchain_probes_item = toolchain_probes_item_data.to_dict()
            toolchain_probes.append(toolchain_probes_item)

        deployment_environments = self.deployment_environments

        deployment_metadata = self.deployment_metadata.to_dict()

        setup_checklist = []
        for setup_checklist_item_data in self.setup_checklist:
            setup_checklist_item = setup_checklist_item_data.to_dict()
            setup_checklist.append(setup_checklist_item)

        issues = []
        for issues_item_data in self.issues:
            issues_item = issues_item_data.to_dict()
            issues.append(issues_item)

        setup_checklist_satisfied_count = self.setup_checklist_satisfied_count

        setup_checklist_total_count = self.setup_checklist_total_count

        issue_count = self.issue_count

        error_count = self.error_count

        warning_count = self.warning_count

        is_ready = self.is_ready

        checkout_path: None | str | Unset
        if isinstance(self.checkout_path, Unset):
            checkout_path = UNSET
        else:
            checkout_path = self.checkout_path

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        harbor_name: None | str | Unset
        if isinstance(self.harbor_name, Unset):
            harbor_name = UNSET
        else:
            harbor_name = self.harbor_name

        checkout_error_code: None | str | Unset
        if isinstance(self.checkout_error_code, Unset):
            checkout_error_code = UNSET
        elif isinstance(self.checkout_error_code, VesselCheckoutErrorCodeEnum):
            checkout_error_code = self.checkout_error_code.value
        else:
            checkout_error_code = self.checkout_error_code

        workflow_profile_id: None | str | Unset
        if isinstance(self.workflow_profile_id, Unset):
            workflow_profile_id = UNSET
        else:
            workflow_profile_id = self.workflow_profile_id

        workflow_profile_name: None | str | Unset
        if isinstance(self.workflow_profile_name, Unset):
            workflow_profile_name = UNSET
        else:
            workflow_profile_name = self.workflow_profile_name

        workflow_profile_scope: None | str | Unset
        if isinstance(self.workflow_profile_scope, Unset):
            workflow_profile_scope = UNSET
        elif isinstance(self.workflow_profile_scope, WorkflowProfileScopeEnum):
            workflow_profile_scope = self.workflow_profile_scope.value
        else:
            workflow_profile_scope = self.workflow_profile_scope

        requested_check_type: None | str | Unset
        if isinstance(self.requested_check_type, Unset):
            requested_check_type = UNSET
        elif isinstance(self.requested_check_type, CheckRunTypeEnum):
            requested_check_type = self.requested_check_type.value
        else:
            requested_check_type = self.requested_check_type

        requested_environment_name: None | str | Unset
        if isinstance(self.requested_environment_name, Unset):
            requested_environment_name = UNSET
        else:
            requested_environment_name = self.requested_environment_name

        current_branch: None | str | Unset
        if isinstance(self.current_branch, Unset):
            current_branch = UNSET
        else:
            current_branch = self.current_branch

        has_uncommitted_changes: bool | None | Unset
        if isinstance(self.has_uncommitted_changes, Unset):
            has_uncommitted_changes = UNSET
        else:
            has_uncommitted_changes = self.has_uncommitted_changes

        is_detached_head: bool | None | Unset
        if isinstance(self.is_detached_head, Unset):
            is_detached_head = UNSET
        else:
            is_detached_head = self.is_detached_head

        commits_ahead: int | None | Unset
        if isinstance(self.commits_ahead, Unset):
            commits_ahead = UNSET
        else:
            commits_ahead = self.commits_ahead

        commits_behind: int | None | Unset
        if isinstance(self.commits_behind, Unset):
            commits_behind = UNSET
        else:
            commits_behind = self.commits_behind

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "VesselId": vessel_id,
                "HasWorkingDirectory": has_working_directory,
                "HasRepositoryContext": has_repository_context,
                "AvailableCheckTypes": available_check_types,
                "DetectedToolchains": detected_toolchains,
                "ToolchainProbes": toolchain_probes,
                "DeploymentEnvironments": deployment_environments,
                "DeploymentMetadata": deployment_metadata,
                "SetupChecklist": setup_checklist,
                "Issues": issues,
                "SetupChecklistSatisfiedCount": setup_checklist_satisfied_count,
                "SetupChecklistTotalCount": setup_checklist_total_count,
                "IssueCount": issue_count,
                "ErrorCount": error_count,
                "WarningCount": warning_count,
                "IsReady": is_ready,
            }
        )
        if checkout_path is not UNSET:
            field_dict["CheckoutPath"] = checkout_path
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if harbor_name is not UNSET:
            field_dict["HarborName"] = harbor_name
        if checkout_error_code is not UNSET:
            field_dict["CheckoutErrorCode"] = checkout_error_code
        if workflow_profile_id is not UNSET:
            field_dict["WorkflowProfileId"] = workflow_profile_id
        if workflow_profile_name is not UNSET:
            field_dict["WorkflowProfileName"] = workflow_profile_name
        if workflow_profile_scope is not UNSET:
            field_dict["WorkflowProfileScope"] = workflow_profile_scope
        if requested_check_type is not UNSET:
            field_dict["RequestedCheckType"] = requested_check_type
        if requested_environment_name is not UNSET:
            field_dict["RequestedEnvironmentName"] = requested_environment_name
        if current_branch is not UNSET:
            field_dict["CurrentBranch"] = current_branch
        if has_uncommitted_changes is not UNSET:
            field_dict["HasUncommittedChanges"] = has_uncommitted_changes
        if is_detached_head is not UNSET:
            field_dict["IsDetachedHead"] = is_detached_head
        if commits_ahead is not UNSET:
            field_dict["CommitsAhead"] = commits_ahead
        if commits_behind is not UNSET:
            field_dict["CommitsBehind"] = commits_behind

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.vessel_deployment_metadata import VesselDeploymentMetadata  # noqa: PLC0415
        from ..models.vessel_readiness_issue import VesselReadinessIssue  # noqa: PLC0415
        from ..models.vessel_setup_checklist_item import VesselSetupChecklistItem  # noqa: PLC0415
        from ..models.vessel_toolchain_probe import VesselToolchainProbe  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        vessel_id = d.pop("VesselId")

        has_working_directory = d.pop("HasWorkingDirectory")

        has_repository_context = d.pop("HasRepositoryContext")

        available_check_types = cast(list[str], d.pop("AvailableCheckTypes"))

        detected_toolchains = cast(list[str], d.pop("DetectedToolchains"))

        toolchain_probes = []
        _toolchain_probes = d.pop("ToolchainProbes")
        for toolchain_probes_item_data in _toolchain_probes:
            toolchain_probes_item = VesselToolchainProbe.from_dict(toolchain_probes_item_data)

            toolchain_probes.append(toolchain_probes_item)

        deployment_environments = cast(list[str], d.pop("DeploymentEnvironments"))

        deployment_metadata = VesselDeploymentMetadata.from_dict(d.pop("DeploymentMetadata"))

        setup_checklist = []
        _setup_checklist = d.pop("SetupChecklist")
        for setup_checklist_item_data in _setup_checklist:
            setup_checklist_item = VesselSetupChecklistItem.from_dict(setup_checklist_item_data)

            setup_checklist.append(setup_checklist_item)

        issues = []
        _issues = d.pop("Issues")
        for issues_item_data in _issues:
            issues_item = VesselReadinessIssue.from_dict(issues_item_data)

            issues.append(issues_item)

        setup_checklist_satisfied_count = d.pop("SetupChecklistSatisfiedCount")

        setup_checklist_total_count = d.pop("SetupChecklistTotalCount")

        issue_count = d.pop("IssueCount")

        error_count = d.pop("ErrorCount")

        warning_count = d.pop("WarningCount")

        is_ready = d.pop("IsReady")

        def _parse_checkout_path(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        checkout_path = _parse_checkout_path(d.pop("CheckoutPath", UNSET))

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        def _parse_harbor_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_name = _parse_harbor_name(d.pop("HarborName", UNSET))

        def _parse_checkout_error_code(data: object) -> None | Unset | VesselCheckoutErrorCodeEnum:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                checkout_error_code_type_0 = VesselCheckoutErrorCodeEnum(data)

                return checkout_error_code_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | VesselCheckoutErrorCodeEnum, data)

        checkout_error_code = _parse_checkout_error_code(d.pop("CheckoutErrorCode", UNSET))

        def _parse_workflow_profile_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        workflow_profile_id = _parse_workflow_profile_id(d.pop("WorkflowProfileId", UNSET))

        def _parse_workflow_profile_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        workflow_profile_name = _parse_workflow_profile_name(d.pop("WorkflowProfileName", UNSET))

        def _parse_workflow_profile_scope(data: object) -> None | Unset | WorkflowProfileScopeEnum:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                workflow_profile_scope_type_0 = WorkflowProfileScopeEnum(data)

                return workflow_profile_scope_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | WorkflowProfileScopeEnum, data)

        workflow_profile_scope = _parse_workflow_profile_scope(d.pop("WorkflowProfileScope", UNSET))

        def _parse_requested_check_type(data: object) -> CheckRunTypeEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                requested_check_type_type_0 = CheckRunTypeEnum(data)

                return requested_check_type_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CheckRunTypeEnum | None | Unset, data)

        requested_check_type = _parse_requested_check_type(d.pop("RequestedCheckType", UNSET))

        def _parse_requested_environment_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        requested_environment_name = _parse_requested_environment_name(d.pop("RequestedEnvironmentName", UNSET))

        def _parse_current_branch(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        current_branch = _parse_current_branch(d.pop("CurrentBranch", UNSET))

        def _parse_has_uncommitted_changes(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        has_uncommitted_changes = _parse_has_uncommitted_changes(d.pop("HasUncommittedChanges", UNSET))

        def _parse_is_detached_head(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        is_detached_head = _parse_is_detached_head(d.pop("IsDetachedHead", UNSET))

        def _parse_commits_ahead(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        commits_ahead = _parse_commits_ahead(d.pop("CommitsAhead", UNSET))

        def _parse_commits_behind(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        commits_behind = _parse_commits_behind(d.pop("CommitsBehind", UNSET))

        vessel_readiness_result = cls(
            vessel_id=vessel_id,
            has_working_directory=has_working_directory,
            has_repository_context=has_repository_context,
            available_check_types=available_check_types,
            detected_toolchains=detected_toolchains,
            toolchain_probes=toolchain_probes,
            deployment_environments=deployment_environments,
            deployment_metadata=deployment_metadata,
            setup_checklist=setup_checklist,
            issues=issues,
            setup_checklist_satisfied_count=setup_checklist_satisfied_count,
            setup_checklist_total_count=setup_checklist_total_count,
            issue_count=issue_count,
            error_count=error_count,
            warning_count=warning_count,
            is_ready=is_ready,
            checkout_path=checkout_path,
            harbor_id=harbor_id,
            harbor_name=harbor_name,
            checkout_error_code=checkout_error_code,
            workflow_profile_id=workflow_profile_id,
            workflow_profile_name=workflow_profile_name,
            workflow_profile_scope=workflow_profile_scope,
            requested_check_type=requested_check_type,
            requested_environment_name=requested_environment_name,
            current_branch=current_branch,
            has_uncommitted_changes=has_uncommitted_changes,
            is_detached_head=is_detached_head,
            commits_ahead=commits_ahead,
            commits_behind=commits_behind,
        )

        vessel_readiness_result.additional_properties = d
        return vessel_readiness_result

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
