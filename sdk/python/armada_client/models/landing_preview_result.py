from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.branch_cleanup_policy_enum import BranchCleanupPolicyEnum
from ..models.check_run_status_enum import CheckRunStatusEnum
from ..models.landing_mode_enum import LandingModeEnum
from ..models.mission_status_enum import MissionStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.landing_preview_issue import LandingPreviewIssue


T = TypeVar("T", bound="LandingPreviewResult")

_WIRE_NAMES = camel_names(
    "VesselId",
    "EffectiveLandingModeSource",
    "TargetBranch",
    "BranchCategory",
    "TargetBranchProtected",
    "RequirePassingChecksToLand",
    "RequirePullRequestForProtectedBranches",
    "RequireMergeQueueForReleaseBranches",
    "HasPassingChecks",
    "IsReadyToLand",
    "ManualLandingOnly",
    "Issues",
    "MissionId",
    "VoyageId",
    "SourceBranch",
    "ProtectedBranchMatch",
    "LandingMode",
    "BranchCleanupPolicy",
    "ExpectedLandingAction",
    "LatestCheckRunId",
    "LatestCheckStatus",
    "LatestCheckSummary",
    "EffectiveLandingMode",
    "MissionStatus",
)


@_attrs_define
class LandingPreviewResult:
    """
    Attributes:
        vessel_id (str):
        effective_landing_mode_source (str):
        target_branch (str):
        branch_category (str):
        target_branch_protected (bool):
        require_passing_checks_to_land (bool):
        require_pull_request_for_protected_branches (bool):
        require_merge_queue_for_release_branches (bool):
        has_passing_checks (bool):
        is_ready_to_land (bool):
        manual_landing_only (bool):
        issues (list[LandingPreviewIssue]):
        mission_id (None | str | Unset):
        voyage_id (None | str | Unset):
        source_branch (None | str | Unset):
        protected_branch_match (None | str | Unset):
        landing_mode (LandingModeEnum | None | Unset):
        branch_cleanup_policy (BranchCleanupPolicyEnum | None | Unset):
        expected_landing_action (None | str | Unset):
        latest_check_run_id (None | str | Unset):
        latest_check_status (CheckRunStatusEnum | None | Unset):
        latest_check_summary (None | str | Unset):
        effective_landing_mode (LandingModeEnum | None | Unset):
        mission_status (MissionStatusEnum | None | Unset):
    """

    vessel_id: str
    effective_landing_mode_source: str
    target_branch: str
    branch_category: str
    target_branch_protected: bool
    require_passing_checks_to_land: bool
    require_pull_request_for_protected_branches: bool
    require_merge_queue_for_release_branches: bool
    has_passing_checks: bool
    is_ready_to_land: bool
    manual_landing_only: bool
    issues: list[LandingPreviewIssue]
    mission_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    source_branch: None | str | Unset = UNSET
    protected_branch_match: None | str | Unset = UNSET
    landing_mode: LandingModeEnum | None | Unset = UNSET
    branch_cleanup_policy: BranchCleanupPolicyEnum | None | Unset = UNSET
    expected_landing_action: None | str | Unset = UNSET
    latest_check_run_id: None | str | Unset = UNSET
    latest_check_status: CheckRunStatusEnum | None | Unset = UNSET
    latest_check_summary: None | str | Unset = UNSET
    effective_landing_mode: LandingModeEnum | None | Unset = UNSET
    mission_status: MissionStatusEnum | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        vessel_id = self.vessel_id

        effective_landing_mode_source = self.effective_landing_mode_source

        target_branch = self.target_branch

        branch_category = self.branch_category

        target_branch_protected = self.target_branch_protected

        require_passing_checks_to_land = self.require_passing_checks_to_land

        require_pull_request_for_protected_branches = self.require_pull_request_for_protected_branches

        require_merge_queue_for_release_branches = self.require_merge_queue_for_release_branches

        has_passing_checks = self.has_passing_checks

        is_ready_to_land = self.is_ready_to_land

        manual_landing_only = self.manual_landing_only

        issues = []
        for issues_item_data in self.issues:
            issues_item = issues_item_data.to_dict()
            issues.append(issues_item)

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        voyage_id: None | str | Unset
        if isinstance(self.voyage_id, Unset):
            voyage_id = UNSET
        else:
            voyage_id = self.voyage_id

        source_branch: None | str | Unset
        if isinstance(self.source_branch, Unset):
            source_branch = UNSET
        else:
            source_branch = self.source_branch

        protected_branch_match: None | str | Unset
        if isinstance(self.protected_branch_match, Unset):
            protected_branch_match = UNSET
        else:
            protected_branch_match = self.protected_branch_match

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

        expected_landing_action: None | str | Unset
        if isinstance(self.expected_landing_action, Unset):
            expected_landing_action = UNSET
        else:
            expected_landing_action = self.expected_landing_action

        latest_check_run_id: None | str | Unset
        if isinstance(self.latest_check_run_id, Unset):
            latest_check_run_id = UNSET
        else:
            latest_check_run_id = self.latest_check_run_id

        latest_check_status: None | str | Unset
        if isinstance(self.latest_check_status, Unset):
            latest_check_status = UNSET
        elif isinstance(self.latest_check_status, CheckRunStatusEnum):
            latest_check_status = self.latest_check_status.value
        else:
            latest_check_status = self.latest_check_status

        latest_check_summary: None | str | Unset
        if isinstance(self.latest_check_summary, Unset):
            latest_check_summary = UNSET
        else:
            latest_check_summary = self.latest_check_summary

        effective_landing_mode: None | str | Unset
        if isinstance(self.effective_landing_mode, Unset):
            effective_landing_mode = UNSET
        elif isinstance(self.effective_landing_mode, LandingModeEnum):
            effective_landing_mode = self.effective_landing_mode.value
        else:
            effective_landing_mode = self.effective_landing_mode

        mission_status: None | str | Unset
        if isinstance(self.mission_status, Unset):
            mission_status = UNSET
        elif isinstance(self.mission_status, MissionStatusEnum):
            mission_status = self.mission_status.value
        else:
            mission_status = self.mission_status

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "VesselId": vessel_id,
                "EffectiveLandingModeSource": effective_landing_mode_source,
                "TargetBranch": target_branch,
                "BranchCategory": branch_category,
                "TargetBranchProtected": target_branch_protected,
                "RequirePassingChecksToLand": require_passing_checks_to_land,
                "RequirePullRequestForProtectedBranches": require_pull_request_for_protected_branches,
                "RequireMergeQueueForReleaseBranches": require_merge_queue_for_release_branches,
                "HasPassingChecks": has_passing_checks,
                "IsReadyToLand": is_ready_to_land,
                "ManualLandingOnly": manual_landing_only,
                "Issues": issues,
            }
        )
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if source_branch is not UNSET:
            field_dict["SourceBranch"] = source_branch
        if protected_branch_match is not UNSET:
            field_dict["ProtectedBranchMatch"] = protected_branch_match
        if landing_mode is not UNSET:
            field_dict["LandingMode"] = landing_mode
        if branch_cleanup_policy is not UNSET:
            field_dict["BranchCleanupPolicy"] = branch_cleanup_policy
        if expected_landing_action is not UNSET:
            field_dict["ExpectedLandingAction"] = expected_landing_action
        if latest_check_run_id is not UNSET:
            field_dict["LatestCheckRunId"] = latest_check_run_id
        if latest_check_status is not UNSET:
            field_dict["LatestCheckStatus"] = latest_check_status
        if latest_check_summary is not UNSET:
            field_dict["LatestCheckSummary"] = latest_check_summary
        if effective_landing_mode is not UNSET:
            field_dict["EffectiveLandingMode"] = effective_landing_mode
        if mission_status is not UNSET:
            field_dict["MissionStatus"] = mission_status

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.landing_preview_issue import LandingPreviewIssue  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        vessel_id = d.pop("VesselId")

        effective_landing_mode_source = d.pop("EffectiveLandingModeSource")

        target_branch = d.pop("TargetBranch")

        branch_category = d.pop("BranchCategory")

        target_branch_protected = d.pop("TargetBranchProtected")

        require_passing_checks_to_land = d.pop("RequirePassingChecksToLand")

        require_pull_request_for_protected_branches = d.pop("RequirePullRequestForProtectedBranches")

        require_merge_queue_for_release_branches = d.pop("RequireMergeQueueForReleaseBranches")

        has_passing_checks = d.pop("HasPassingChecks")

        is_ready_to_land = d.pop("IsReadyToLand")

        manual_landing_only = d.pop("ManualLandingOnly")

        issues = []
        _issues = d.pop("Issues")
        for issues_item_data in _issues:
            issues_item = LandingPreviewIssue.from_dict(issues_item_data)

            issues.append(issues_item)

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_id = _parse_voyage_id(d.pop("VoyageId", UNSET))

        def _parse_source_branch(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source_branch = _parse_source_branch(d.pop("SourceBranch", UNSET))

        def _parse_protected_branch_match(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        protected_branch_match = _parse_protected_branch_match(d.pop("ProtectedBranchMatch", UNSET))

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

        def _parse_expected_landing_action(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        expected_landing_action = _parse_expected_landing_action(d.pop("ExpectedLandingAction", UNSET))

        def _parse_latest_check_run_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        latest_check_run_id = _parse_latest_check_run_id(d.pop("LatestCheckRunId", UNSET))

        def _parse_latest_check_status(data: object) -> CheckRunStatusEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                latest_check_status_type_0 = CheckRunStatusEnum(data)

                return latest_check_status_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CheckRunStatusEnum | None | Unset, data)

        latest_check_status = _parse_latest_check_status(d.pop("LatestCheckStatus", UNSET))

        def _parse_latest_check_summary(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        latest_check_summary = _parse_latest_check_summary(d.pop("LatestCheckSummary", UNSET))

        def _parse_effective_landing_mode(data: object) -> LandingModeEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                effective_landing_mode_type_0 = LandingModeEnum(data)

                return effective_landing_mode_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(LandingModeEnum | None | Unset, data)

        effective_landing_mode = _parse_effective_landing_mode(d.pop("EffectiveLandingMode", UNSET))

        def _parse_mission_status(data: object) -> MissionStatusEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                mission_status_type_0 = MissionStatusEnum(data)

                return mission_status_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MissionStatusEnum | None | Unset, data)

        mission_status = _parse_mission_status(d.pop("MissionStatus", UNSET))

        landing_preview_result = cls(
            vessel_id=vessel_id,
            effective_landing_mode_source=effective_landing_mode_source,
            target_branch=target_branch,
            branch_category=branch_category,
            target_branch_protected=target_branch_protected,
            require_passing_checks_to_land=require_passing_checks_to_land,
            require_pull_request_for_protected_branches=require_pull_request_for_protected_branches,
            require_merge_queue_for_release_branches=require_merge_queue_for_release_branches,
            has_passing_checks=has_passing_checks,
            is_ready_to_land=is_ready_to_land,
            manual_landing_only=manual_landing_only,
            issues=issues,
            mission_id=mission_id,
            voyage_id=voyage_id,
            source_branch=source_branch,
            protected_branch_match=protected_branch_match,
            landing_mode=landing_mode,
            branch_cleanup_policy=branch_cleanup_policy,
            expected_landing_action=expected_landing_action,
            latest_check_run_id=latest_check_run_id,
            latest_check_status=latest_check_status,
            latest_check_summary=latest_check_summary,
            effective_landing_mode=effective_landing_mode,
            mission_status=mission_status,
        )

        landing_preview_result.additional_properties = d
        return landing_preview_result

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
