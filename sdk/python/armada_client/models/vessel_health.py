from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.vessel_health_status_enum import VesselHealthStatusEnum
from ..models.vulnerability_severity_enum import VulnerabilitySeverityEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="VesselHealth")

_WIRE_NAMES = camel_names(
    "VesselId",
    "OverallStatus",
    "MaxVulnerabilitySeverity",
    "DependencyStatus",
    "VulnerabilityStatus",
    "TestInfraStatus",
    "CiStatus",
    "DivergenceStatus",
    "WorkingTreeStatus",
    "BranchStatus",
    "ReadinessStatus",
    "MissionOutcomeStatus",
    "CreatedUtc",
    "LastUpdateUtc",
    "Id",
    "TenantId",
    "EvaluatedUtc",
    "EvaluationDurationMs",
    "ErrorCode",
    "EvaluatedPath",
    "CurrentBranch",
    "IsDirty",
    "UntrackedCount",
    "AheadOfDefault",
    "BehindDefault",
    "AheadOfUpstream",
    "BehindUpstream",
    "LastCommitUtc",
    "BranchCount",
    "StaleBranchCount",
    "ArmadaBranchCount",
    "PrimaryLanguage",
    "ProjectCount",
    "OutdatedCount",
    "OutdatedMajorCount",
    "VulnerableCount",
    "LastCheckRunStatus",
    "HasCiConfig",
    "HasLicense",
    "HasReadme",
    "ReadinessErrorCount",
    "RecentMissionFailureCount",
    "ManifestHash",
    "DependenciesEvaluatedUtc",
    "VesselName",
    "FleetId",
    "FleetName",
)


@_attrs_define
class VesselHealth:
    """
    Attributes:
        vessel_id (str):
        overall_status (VesselHealthStatusEnum):
        max_vulnerability_severity (VulnerabilitySeverityEnum):
        dependency_status (VesselHealthStatusEnum):
        vulnerability_status (VesselHealthStatusEnum):
        test_infra_status (VesselHealthStatusEnum):
        ci_status (VesselHealthStatusEnum):
        divergence_status (VesselHealthStatusEnum):
        working_tree_status (VesselHealthStatusEnum):
        branch_status (VesselHealthStatusEnum):
        readiness_status (VesselHealthStatusEnum):
        mission_outcome_status (VesselHealthStatusEnum):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        id (None | str | Unset):
        tenant_id (None | str | Unset):
        evaluated_utc (datetime.datetime | None | Unset):
        evaluation_duration_ms (int | None | Unset):
        error_code (None | str | Unset):
        evaluated_path (None | str | Unset):
        current_branch (None | str | Unset):
        is_dirty (bool | None | Unset):
        untracked_count (int | None | Unset):
        ahead_of_default (int | None | Unset):
        behind_default (int | None | Unset):
        ahead_of_upstream (int | None | Unset):
        behind_upstream (int | None | Unset):
        last_commit_utc (datetime.datetime | None | Unset):
        branch_count (int | None | Unset):
        stale_branch_count (int | None | Unset):
        armada_branch_count (int | None | Unset):
        primary_language (None | str | Unset):
        project_count (int | None | Unset):
        outdated_count (int | None | Unset):
        outdated_major_count (int | None | Unset):
        vulnerable_count (int | None | Unset):
        last_check_run_status (None | str | Unset):
        has_ci_config (bool | None | Unset):
        has_license (bool | None | Unset):
        has_readme (bool | None | Unset):
        readiness_error_count (int | None | Unset):
        recent_mission_failure_count (int | None | Unset):
        manifest_hash (None | str | Unset):
        dependencies_evaluated_utc (datetime.datetime | None | Unset):
        vessel_name (None | str | Unset):
        fleet_id (None | str | Unset):
        fleet_name (None | str | Unset):
    """

    vessel_id: str
    overall_status: VesselHealthStatusEnum
    max_vulnerability_severity: VulnerabilitySeverityEnum
    dependency_status: VesselHealthStatusEnum
    vulnerability_status: VesselHealthStatusEnum
    test_infra_status: VesselHealthStatusEnum
    ci_status: VesselHealthStatusEnum
    divergence_status: VesselHealthStatusEnum
    working_tree_status: VesselHealthStatusEnum
    branch_status: VesselHealthStatusEnum
    readiness_status: VesselHealthStatusEnum
    mission_outcome_status: VesselHealthStatusEnum
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    id: None | str | Unset = UNSET
    tenant_id: None | str | Unset = UNSET
    evaluated_utc: datetime.datetime | None | Unset = UNSET
    evaluation_duration_ms: int | None | Unset = UNSET
    error_code: None | str | Unset = UNSET
    evaluated_path: None | str | Unset = UNSET
    current_branch: None | str | Unset = UNSET
    is_dirty: bool | None | Unset = UNSET
    untracked_count: int | None | Unset = UNSET
    ahead_of_default: int | None | Unset = UNSET
    behind_default: int | None | Unset = UNSET
    ahead_of_upstream: int | None | Unset = UNSET
    behind_upstream: int | None | Unset = UNSET
    last_commit_utc: datetime.datetime | None | Unset = UNSET
    branch_count: int | None | Unset = UNSET
    stale_branch_count: int | None | Unset = UNSET
    armada_branch_count: int | None | Unset = UNSET
    primary_language: None | str | Unset = UNSET
    project_count: int | None | Unset = UNSET
    outdated_count: int | None | Unset = UNSET
    outdated_major_count: int | None | Unset = UNSET
    vulnerable_count: int | None | Unset = UNSET
    last_check_run_status: None | str | Unset = UNSET
    has_ci_config: bool | None | Unset = UNSET
    has_license: bool | None | Unset = UNSET
    has_readme: bool | None | Unset = UNSET
    readiness_error_count: int | None | Unset = UNSET
    recent_mission_failure_count: int | None | Unset = UNSET
    manifest_hash: None | str | Unset = UNSET
    dependencies_evaluated_utc: datetime.datetime | None | Unset = UNSET
    vessel_name: None | str | Unset = UNSET
    fleet_id: None | str | Unset = UNSET
    fleet_name: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        vessel_id = self.vessel_id

        overall_status = self.overall_status.value

        max_vulnerability_severity = self.max_vulnerability_severity.value

        dependency_status = self.dependency_status.value

        vulnerability_status = self.vulnerability_status.value

        test_infra_status = self.test_infra_status.value

        ci_status = self.ci_status.value

        divergence_status = self.divergence_status.value

        working_tree_status = self.working_tree_status.value

        branch_status = self.branch_status.value

        readiness_status = self.readiness_status.value

        mission_outcome_status = self.mission_outcome_status.value

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        id: None | str | Unset
        if isinstance(self.id, Unset):
            id = UNSET
        else:
            id = self.id

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        evaluated_utc: None | str | Unset
        if isinstance(self.evaluated_utc, Unset):
            evaluated_utc = UNSET
        elif isinstance(self.evaluated_utc, datetime.datetime):
            evaluated_utc = utc_text(self.evaluated_utc)
        else:
            evaluated_utc = self.evaluated_utc

        evaluation_duration_ms: int | None | Unset
        if isinstance(self.evaluation_duration_ms, Unset):
            evaluation_duration_ms = UNSET
        else:
            evaluation_duration_ms = self.evaluation_duration_ms

        error_code: None | str | Unset
        if isinstance(self.error_code, Unset):
            error_code = UNSET
        else:
            error_code = self.error_code

        evaluated_path: None | str | Unset
        if isinstance(self.evaluated_path, Unset):
            evaluated_path = UNSET
        else:
            evaluated_path = self.evaluated_path

        current_branch: None | str | Unset
        if isinstance(self.current_branch, Unset):
            current_branch = UNSET
        else:
            current_branch = self.current_branch

        is_dirty: bool | None | Unset
        if isinstance(self.is_dirty, Unset):
            is_dirty = UNSET
        else:
            is_dirty = self.is_dirty

        untracked_count: int | None | Unset
        if isinstance(self.untracked_count, Unset):
            untracked_count = UNSET
        else:
            untracked_count = self.untracked_count

        ahead_of_default: int | None | Unset
        if isinstance(self.ahead_of_default, Unset):
            ahead_of_default = UNSET
        else:
            ahead_of_default = self.ahead_of_default

        behind_default: int | None | Unset
        if isinstance(self.behind_default, Unset):
            behind_default = UNSET
        else:
            behind_default = self.behind_default

        ahead_of_upstream: int | None | Unset
        if isinstance(self.ahead_of_upstream, Unset):
            ahead_of_upstream = UNSET
        else:
            ahead_of_upstream = self.ahead_of_upstream

        behind_upstream: int | None | Unset
        if isinstance(self.behind_upstream, Unset):
            behind_upstream = UNSET
        else:
            behind_upstream = self.behind_upstream

        last_commit_utc: None | str | Unset
        if isinstance(self.last_commit_utc, Unset):
            last_commit_utc = UNSET
        elif isinstance(self.last_commit_utc, datetime.datetime):
            last_commit_utc = utc_text(self.last_commit_utc)
        else:
            last_commit_utc = self.last_commit_utc

        branch_count: int | None | Unset
        if isinstance(self.branch_count, Unset):
            branch_count = UNSET
        else:
            branch_count = self.branch_count

        stale_branch_count: int | None | Unset
        if isinstance(self.stale_branch_count, Unset):
            stale_branch_count = UNSET
        else:
            stale_branch_count = self.stale_branch_count

        armada_branch_count: int | None | Unset
        if isinstance(self.armada_branch_count, Unset):
            armada_branch_count = UNSET
        else:
            armada_branch_count = self.armada_branch_count

        primary_language: None | str | Unset
        if isinstance(self.primary_language, Unset):
            primary_language = UNSET
        else:
            primary_language = self.primary_language

        project_count: int | None | Unset
        if isinstance(self.project_count, Unset):
            project_count = UNSET
        else:
            project_count = self.project_count

        outdated_count: int | None | Unset
        if isinstance(self.outdated_count, Unset):
            outdated_count = UNSET
        else:
            outdated_count = self.outdated_count

        outdated_major_count: int | None | Unset
        if isinstance(self.outdated_major_count, Unset):
            outdated_major_count = UNSET
        else:
            outdated_major_count = self.outdated_major_count

        vulnerable_count: int | None | Unset
        if isinstance(self.vulnerable_count, Unset):
            vulnerable_count = UNSET
        else:
            vulnerable_count = self.vulnerable_count

        last_check_run_status: None | str | Unset
        if isinstance(self.last_check_run_status, Unset):
            last_check_run_status = UNSET
        else:
            last_check_run_status = self.last_check_run_status

        has_ci_config: bool | None | Unset
        if isinstance(self.has_ci_config, Unset):
            has_ci_config = UNSET
        else:
            has_ci_config = self.has_ci_config

        has_license: bool | None | Unset
        if isinstance(self.has_license, Unset):
            has_license = UNSET
        else:
            has_license = self.has_license

        has_readme: bool | None | Unset
        if isinstance(self.has_readme, Unset):
            has_readme = UNSET
        else:
            has_readme = self.has_readme

        readiness_error_count: int | None | Unset
        if isinstance(self.readiness_error_count, Unset):
            readiness_error_count = UNSET
        else:
            readiness_error_count = self.readiness_error_count

        recent_mission_failure_count: int | None | Unset
        if isinstance(self.recent_mission_failure_count, Unset):
            recent_mission_failure_count = UNSET
        else:
            recent_mission_failure_count = self.recent_mission_failure_count

        manifest_hash: None | str | Unset
        if isinstance(self.manifest_hash, Unset):
            manifest_hash = UNSET
        else:
            manifest_hash = self.manifest_hash

        dependencies_evaluated_utc: None | str | Unset
        if isinstance(self.dependencies_evaluated_utc, Unset):
            dependencies_evaluated_utc = UNSET
        elif isinstance(self.dependencies_evaluated_utc, datetime.datetime):
            dependencies_evaluated_utc = utc_text(self.dependencies_evaluated_utc)
        else:
            dependencies_evaluated_utc = self.dependencies_evaluated_utc

        vessel_name: None | str | Unset
        if isinstance(self.vessel_name, Unset):
            vessel_name = UNSET
        else:
            vessel_name = self.vessel_name

        fleet_id: None | str | Unset
        if isinstance(self.fleet_id, Unset):
            fleet_id = UNSET
        else:
            fleet_id = self.fleet_id

        fleet_name: None | str | Unset
        if isinstance(self.fleet_name, Unset):
            fleet_name = UNSET
        else:
            fleet_name = self.fleet_name

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "VesselId": vessel_id,
                "OverallStatus": overall_status,
                "MaxVulnerabilitySeverity": max_vulnerability_severity,
                "DependencyStatus": dependency_status,
                "VulnerabilityStatus": vulnerability_status,
                "TestInfraStatus": test_infra_status,
                "CiStatus": ci_status,
                "DivergenceStatus": divergence_status,
                "WorkingTreeStatus": working_tree_status,
                "BranchStatus": branch_status,
                "ReadinessStatus": readiness_status,
                "MissionOutcomeStatus": mission_outcome_status,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if id is not UNSET:
            field_dict["Id"] = id
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if evaluated_utc is not UNSET:
            field_dict["EvaluatedUtc"] = evaluated_utc
        if evaluation_duration_ms is not UNSET:
            field_dict["EvaluationDurationMs"] = evaluation_duration_ms
        if error_code is not UNSET:
            field_dict["ErrorCode"] = error_code
        if evaluated_path is not UNSET:
            field_dict["EvaluatedPath"] = evaluated_path
        if current_branch is not UNSET:
            field_dict["CurrentBranch"] = current_branch
        if is_dirty is not UNSET:
            field_dict["IsDirty"] = is_dirty
        if untracked_count is not UNSET:
            field_dict["UntrackedCount"] = untracked_count
        if ahead_of_default is not UNSET:
            field_dict["AheadOfDefault"] = ahead_of_default
        if behind_default is not UNSET:
            field_dict["BehindDefault"] = behind_default
        if ahead_of_upstream is not UNSET:
            field_dict["AheadOfUpstream"] = ahead_of_upstream
        if behind_upstream is not UNSET:
            field_dict["BehindUpstream"] = behind_upstream
        if last_commit_utc is not UNSET:
            field_dict["LastCommitUtc"] = last_commit_utc
        if branch_count is not UNSET:
            field_dict["BranchCount"] = branch_count
        if stale_branch_count is not UNSET:
            field_dict["StaleBranchCount"] = stale_branch_count
        if armada_branch_count is not UNSET:
            field_dict["ArmadaBranchCount"] = armada_branch_count
        if primary_language is not UNSET:
            field_dict["PrimaryLanguage"] = primary_language
        if project_count is not UNSET:
            field_dict["ProjectCount"] = project_count
        if outdated_count is not UNSET:
            field_dict["OutdatedCount"] = outdated_count
        if outdated_major_count is not UNSET:
            field_dict["OutdatedMajorCount"] = outdated_major_count
        if vulnerable_count is not UNSET:
            field_dict["VulnerableCount"] = vulnerable_count
        if last_check_run_status is not UNSET:
            field_dict["LastCheckRunStatus"] = last_check_run_status
        if has_ci_config is not UNSET:
            field_dict["HasCiConfig"] = has_ci_config
        if has_license is not UNSET:
            field_dict["HasLicense"] = has_license
        if has_readme is not UNSET:
            field_dict["HasReadme"] = has_readme
        if readiness_error_count is not UNSET:
            field_dict["ReadinessErrorCount"] = readiness_error_count
        if recent_mission_failure_count is not UNSET:
            field_dict["RecentMissionFailureCount"] = recent_mission_failure_count
        if manifest_hash is not UNSET:
            field_dict["ManifestHash"] = manifest_hash
        if dependencies_evaluated_utc is not UNSET:
            field_dict["DependenciesEvaluatedUtc"] = dependencies_evaluated_utc
        if vessel_name is not UNSET:
            field_dict["VesselName"] = vessel_name
        if fleet_id is not UNSET:
            field_dict["FleetId"] = fleet_id
        if fleet_name is not UNSET:
            field_dict["FleetName"] = fleet_name

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        vessel_id = d.pop("VesselId")

        overall_status = VesselHealthStatusEnum(d.pop("OverallStatus"))

        max_vulnerability_severity = VulnerabilitySeverityEnum(d.pop("MaxVulnerabilitySeverity"))

        dependency_status = VesselHealthStatusEnum(d.pop("DependencyStatus"))

        vulnerability_status = VesselHealthStatusEnum(d.pop("VulnerabilityStatus"))

        test_infra_status = VesselHealthStatusEnum(d.pop("TestInfraStatus"))

        ci_status = VesselHealthStatusEnum(d.pop("CiStatus"))

        divergence_status = VesselHealthStatusEnum(d.pop("DivergenceStatus"))

        working_tree_status = VesselHealthStatusEnum(d.pop("WorkingTreeStatus"))

        branch_status = VesselHealthStatusEnum(d.pop("BranchStatus"))

        readiness_status = VesselHealthStatusEnum(d.pop("ReadinessStatus"))

        mission_outcome_status = VesselHealthStatusEnum(d.pop("MissionOutcomeStatus"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        id = _parse_id(d.pop("Id", UNSET))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_evaluated_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                evaluated_utc_type_0 = datetime.datetime.fromisoformat(data)

                return evaluated_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        evaluated_utc = _parse_evaluated_utc(d.pop("EvaluatedUtc", UNSET))

        def _parse_evaluation_duration_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        evaluation_duration_ms = _parse_evaluation_duration_ms(d.pop("EvaluationDurationMs", UNSET))

        def _parse_error_code(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        error_code = _parse_error_code(d.pop("ErrorCode", UNSET))

        def _parse_evaluated_path(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        evaluated_path = _parse_evaluated_path(d.pop("EvaluatedPath", UNSET))

        def _parse_current_branch(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        current_branch = _parse_current_branch(d.pop("CurrentBranch", UNSET))

        def _parse_is_dirty(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        is_dirty = _parse_is_dirty(d.pop("IsDirty", UNSET))

        def _parse_untracked_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        untracked_count = _parse_untracked_count(d.pop("UntrackedCount", UNSET))

        def _parse_ahead_of_default(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        ahead_of_default = _parse_ahead_of_default(d.pop("AheadOfDefault", UNSET))

        def _parse_behind_default(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        behind_default = _parse_behind_default(d.pop("BehindDefault", UNSET))

        def _parse_ahead_of_upstream(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        ahead_of_upstream = _parse_ahead_of_upstream(d.pop("AheadOfUpstream", UNSET))

        def _parse_behind_upstream(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        behind_upstream = _parse_behind_upstream(d.pop("BehindUpstream", UNSET))

        def _parse_last_commit_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_commit_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_commit_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_commit_utc = _parse_last_commit_utc(d.pop("LastCommitUtc", UNSET))

        def _parse_branch_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        branch_count = _parse_branch_count(d.pop("BranchCount", UNSET))

        def _parse_stale_branch_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        stale_branch_count = _parse_stale_branch_count(d.pop("StaleBranchCount", UNSET))

        def _parse_armada_branch_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        armada_branch_count = _parse_armada_branch_count(d.pop("ArmadaBranchCount", UNSET))

        def _parse_primary_language(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        primary_language = _parse_primary_language(d.pop("PrimaryLanguage", UNSET))

        def _parse_project_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        project_count = _parse_project_count(d.pop("ProjectCount", UNSET))

        def _parse_outdated_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        outdated_count = _parse_outdated_count(d.pop("OutdatedCount", UNSET))

        def _parse_outdated_major_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        outdated_major_count = _parse_outdated_major_count(d.pop("OutdatedMajorCount", UNSET))

        def _parse_vulnerable_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        vulnerable_count = _parse_vulnerable_count(d.pop("VulnerableCount", UNSET))

        def _parse_last_check_run_status(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        last_check_run_status = _parse_last_check_run_status(d.pop("LastCheckRunStatus", UNSET))

        def _parse_has_ci_config(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        has_ci_config = _parse_has_ci_config(d.pop("HasCiConfig", UNSET))

        def _parse_has_license(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        has_license = _parse_has_license(d.pop("HasLicense", UNSET))

        def _parse_has_readme(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        has_readme = _parse_has_readme(d.pop("HasReadme", UNSET))

        def _parse_readiness_error_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        readiness_error_count = _parse_readiness_error_count(d.pop("ReadinessErrorCount", UNSET))

        def _parse_recent_mission_failure_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        recent_mission_failure_count = _parse_recent_mission_failure_count(d.pop("RecentMissionFailureCount", UNSET))

        def _parse_manifest_hash(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        manifest_hash = _parse_manifest_hash(d.pop("ManifestHash", UNSET))

        def _parse_dependencies_evaluated_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                dependencies_evaluated_utc_type_0 = datetime.datetime.fromisoformat(data)

                return dependencies_evaluated_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        dependencies_evaluated_utc = _parse_dependencies_evaluated_utc(d.pop("DependenciesEvaluatedUtc", UNSET))

        def _parse_vessel_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_name = _parse_vessel_name(d.pop("VesselName", UNSET))

        def _parse_fleet_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        fleet_id = _parse_fleet_id(d.pop("FleetId", UNSET))

        def _parse_fleet_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        fleet_name = _parse_fleet_name(d.pop("FleetName", UNSET))

        vessel_health = cls(
            vessel_id=vessel_id,
            overall_status=overall_status,
            max_vulnerability_severity=max_vulnerability_severity,
            dependency_status=dependency_status,
            vulnerability_status=vulnerability_status,
            test_infra_status=test_infra_status,
            ci_status=ci_status,
            divergence_status=divergence_status,
            working_tree_status=working_tree_status,
            branch_status=branch_status,
            readiness_status=readiness_status,
            mission_outcome_status=mission_outcome_status,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            id=id,
            tenant_id=tenant_id,
            evaluated_utc=evaluated_utc,
            evaluation_duration_ms=evaluation_duration_ms,
            error_code=error_code,
            evaluated_path=evaluated_path,
            current_branch=current_branch,
            is_dirty=is_dirty,
            untracked_count=untracked_count,
            ahead_of_default=ahead_of_default,
            behind_default=behind_default,
            ahead_of_upstream=ahead_of_upstream,
            behind_upstream=behind_upstream,
            last_commit_utc=last_commit_utc,
            branch_count=branch_count,
            stale_branch_count=stale_branch_count,
            armada_branch_count=armada_branch_count,
            primary_language=primary_language,
            project_count=project_count,
            outdated_count=outdated_count,
            outdated_major_count=outdated_major_count,
            vulnerable_count=vulnerable_count,
            last_check_run_status=last_check_run_status,
            has_ci_config=has_ci_config,
            has_license=has_license,
            has_readme=has_readme,
            readiness_error_count=readiness_error_count,
            recent_mission_failure_count=recent_mission_failure_count,
            manifest_hash=manifest_hash,
            dependencies_evaluated_utc=dependencies_evaluated_utc,
            vessel_name=vessel_name,
            fleet_id=fleet_id,
            fleet_name=fleet_name,
        )

        vessel_health.additional_properties = d
        return vessel_health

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
