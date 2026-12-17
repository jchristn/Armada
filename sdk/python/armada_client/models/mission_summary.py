from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..models.mission_branch_strategy_enum import MissionBranchStrategyEnum
from ..models.mission_failure_kind_enum import MissionFailureKindEnum
from ..models.mission_status_enum import MissionStatusEnum
from ..models.review_deny_action_enum import ReviewDenyActionEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="MissionSummary")

_WIRE_NAMES = camel_names(
    "Id",
    "Title",
    "Status",
    "Priority",
    "BranchStrategy",
    "Depth",
    "WaitForVoyageWorkers",
    "IsEvaluation",
    "RequiresReview",
    "ReviewDenyAction",
    "DescriptionLength",
    "DiffSnapshotLength",
    "AgentOutputLength",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
    "VoyageId",
    "VesselId",
    "CaptainId",
    "ParentMissionId",
    "ReadyUtc",
    "AssignedUtc",
    "EmployeeName",
    "EmployeeId",
    "Duty",
    "DependsOnMissionId",
    "BranchName",
    "DockId",
    "ProcessId",
    "PrUrl",
    "CommitHash",
    "FailureReason",
    "FailureKind",
    "ReviewComment",
    "ReviewedByUserId",
    "ReviewRequestedUtc",
    "ReviewDeadlineUtc",
    "ReviewedUtc",
    "StartedUtc",
    "CompletedUtc",
    "TotalRuntimeMs",
)


@_attrs_define
class MissionSummary:
    """
    Attributes:
        id (str):
        title (str):
        status (MissionStatusEnum):
        priority (int):
        branch_strategy (MissionBranchStrategyEnum):
        depth (int):
        wait_for_voyage_workers (bool):
        is_evaluation (bool):
        requires_review (bool):
        review_deny_action (ReviewDenyActionEnum):
        description_length (int):
        diff_snapshot_length (int):
        agent_output_length (int):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        voyage_id (None | str | Unset):
        vessel_id (None | str | Unset):
        captain_id (None | str | Unset):
        parent_mission_id (None | str | Unset):
        ready_utc (datetime.datetime | None | Unset):
        assigned_utc (datetime.datetime | None | Unset):
        employee_name (None | str | Unset):
        employee_id (None | str | Unset):
        duty (DutyEnum | None | Unset):
        depends_on_mission_id (None | str | Unset):
        branch_name (None | str | Unset):
        dock_id (None | str | Unset):
        process_id (int | None | Unset):
        pr_url (None | str | Unset):
        commit_hash (None | str | Unset):
        failure_reason (None | str | Unset):
        failure_kind (MissionFailureKindEnum | None | Unset):
        review_comment (None | str | Unset):
        reviewed_by_user_id (None | str | Unset):
        review_requested_utc (datetime.datetime | None | Unset):
        review_deadline_utc (datetime.datetime | None | Unset):
        reviewed_utc (datetime.datetime | None | Unset):
        started_utc (datetime.datetime | None | Unset):
        completed_utc (datetime.datetime | None | Unset):
        total_runtime_ms (int | None | Unset):
    """

    id: str
    title: str
    status: MissionStatusEnum
    priority: int
    branch_strategy: MissionBranchStrategyEnum
    depth: int
    wait_for_voyage_workers: bool
    is_evaluation: bool
    requires_review: bool
    review_deny_action: ReviewDenyActionEnum
    description_length: int
    diff_snapshot_length: int
    agent_output_length: int
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    parent_mission_id: None | str | Unset = UNSET
    ready_utc: datetime.datetime | None | Unset = UNSET
    assigned_utc: datetime.datetime | None | Unset = UNSET
    employee_name: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    duty: DutyEnum | None | Unset = UNSET
    depends_on_mission_id: None | str | Unset = UNSET
    branch_name: None | str | Unset = UNSET
    dock_id: None | str | Unset = UNSET
    process_id: int | None | Unset = UNSET
    pr_url: None | str | Unset = UNSET
    commit_hash: None | str | Unset = UNSET
    failure_reason: None | str | Unset = UNSET
    failure_kind: MissionFailureKindEnum | None | Unset = UNSET
    review_comment: None | str | Unset = UNSET
    reviewed_by_user_id: None | str | Unset = UNSET
    review_requested_utc: datetime.datetime | None | Unset = UNSET
    review_deadline_utc: datetime.datetime | None | Unset = UNSET
    reviewed_utc: datetime.datetime | None | Unset = UNSET
    started_utc: datetime.datetime | None | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    total_runtime_ms: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        title = self.title

        status = self.status.value

        priority = self.priority

        branch_strategy = self.branch_strategy.value

        depth = self.depth

        wait_for_voyage_workers = self.wait_for_voyage_workers

        is_evaluation = self.is_evaluation

        requires_review = self.requires_review

        review_deny_action = self.review_deny_action.value

        description_length = self.description_length

        diff_snapshot_length = self.diff_snapshot_length

        agent_output_length = self.agent_output_length

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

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

        voyage_id: None | str | Unset
        if isinstance(self.voyage_id, Unset):
            voyage_id = UNSET
        else:
            voyage_id = self.voyage_id

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

        parent_mission_id: None | str | Unset
        if isinstance(self.parent_mission_id, Unset):
            parent_mission_id = UNSET
        else:
            parent_mission_id = self.parent_mission_id

        ready_utc: None | str | Unset
        if isinstance(self.ready_utc, Unset):
            ready_utc = UNSET
        elif isinstance(self.ready_utc, datetime.datetime):
            ready_utc = utc_text(self.ready_utc)
        else:
            ready_utc = self.ready_utc

        assigned_utc: None | str | Unset
        if isinstance(self.assigned_utc, Unset):
            assigned_utc = UNSET
        elif isinstance(self.assigned_utc, datetime.datetime):
            assigned_utc = utc_text(self.assigned_utc)
        else:
            assigned_utc = self.assigned_utc

        employee_name: None | str | Unset
        if isinstance(self.employee_name, Unset):
            employee_name = UNSET
        else:
            employee_name = self.employee_name

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        duty: None | str | Unset
        if isinstance(self.duty, Unset):
            duty = UNSET
        elif isinstance(self.duty, DutyEnum):
            duty = self.duty.value
        else:
            duty = self.duty

        depends_on_mission_id: None | str | Unset
        if isinstance(self.depends_on_mission_id, Unset):
            depends_on_mission_id = UNSET
        else:
            depends_on_mission_id = self.depends_on_mission_id

        branch_name: None | str | Unset
        if isinstance(self.branch_name, Unset):
            branch_name = UNSET
        else:
            branch_name = self.branch_name

        dock_id: None | str | Unset
        if isinstance(self.dock_id, Unset):
            dock_id = UNSET
        else:
            dock_id = self.dock_id

        process_id: int | None | Unset
        if isinstance(self.process_id, Unset):
            process_id = UNSET
        else:
            process_id = self.process_id

        pr_url: None | str | Unset
        if isinstance(self.pr_url, Unset):
            pr_url = UNSET
        else:
            pr_url = self.pr_url

        commit_hash: None | str | Unset
        if isinstance(self.commit_hash, Unset):
            commit_hash = UNSET
        else:
            commit_hash = self.commit_hash

        failure_reason: None | str | Unset
        if isinstance(self.failure_reason, Unset):
            failure_reason = UNSET
        else:
            failure_reason = self.failure_reason

        failure_kind: None | str | Unset
        if isinstance(self.failure_kind, Unset):
            failure_kind = UNSET
        elif isinstance(self.failure_kind, MissionFailureKindEnum):
            failure_kind = self.failure_kind.value
        else:
            failure_kind = self.failure_kind

        review_comment: None | str | Unset
        if isinstance(self.review_comment, Unset):
            review_comment = UNSET
        else:
            review_comment = self.review_comment

        reviewed_by_user_id: None | str | Unset
        if isinstance(self.reviewed_by_user_id, Unset):
            reviewed_by_user_id = UNSET
        else:
            reviewed_by_user_id = self.reviewed_by_user_id

        review_requested_utc: None | str | Unset
        if isinstance(self.review_requested_utc, Unset):
            review_requested_utc = UNSET
        elif isinstance(self.review_requested_utc, datetime.datetime):
            review_requested_utc = utc_text(self.review_requested_utc)
        else:
            review_requested_utc = self.review_requested_utc

        review_deadline_utc: None | str | Unset
        if isinstance(self.review_deadline_utc, Unset):
            review_deadline_utc = UNSET
        elif isinstance(self.review_deadline_utc, datetime.datetime):
            review_deadline_utc = utc_text(self.review_deadline_utc)
        else:
            review_deadline_utc = self.review_deadline_utc

        reviewed_utc: None | str | Unset
        if isinstance(self.reviewed_utc, Unset):
            reviewed_utc = UNSET
        elif isinstance(self.reviewed_utc, datetime.datetime):
            reviewed_utc = utc_text(self.reviewed_utc)
        else:
            reviewed_utc = self.reviewed_utc

        started_utc: None | str | Unset
        if isinstance(self.started_utc, Unset):
            started_utc = UNSET
        elif isinstance(self.started_utc, datetime.datetime):
            started_utc = utc_text(self.started_utc)
        else:
            started_utc = self.started_utc

        completed_utc: None | str | Unset
        if isinstance(self.completed_utc, Unset):
            completed_utc = UNSET
        elif isinstance(self.completed_utc, datetime.datetime):
            completed_utc = utc_text(self.completed_utc)
        else:
            completed_utc = self.completed_utc

        total_runtime_ms: int | None | Unset
        if isinstance(self.total_runtime_ms, Unset):
            total_runtime_ms = UNSET
        else:
            total_runtime_ms = self.total_runtime_ms

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Title": title,
                "Status": status,
                "Priority": priority,
                "BranchStrategy": branch_strategy,
                "Depth": depth,
                "WaitForVoyageWorkers": wait_for_voyage_workers,
                "IsEvaluation": is_evaluation,
                "RequiresReview": requires_review,
                "ReviewDenyAction": review_deny_action,
                "DescriptionLength": description_length,
                "DiffSnapshotLength": diff_snapshot_length,
                "AgentOutputLength": agent_output_length,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if parent_mission_id is not UNSET:
            field_dict["ParentMissionId"] = parent_mission_id
        if ready_utc is not UNSET:
            field_dict["ReadyUtc"] = ready_utc
        if assigned_utc is not UNSET:
            field_dict["AssignedUtc"] = assigned_utc
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if duty is not UNSET:
            field_dict["Duty"] = duty
        if depends_on_mission_id is not UNSET:
            field_dict["DependsOnMissionId"] = depends_on_mission_id
        if branch_name is not UNSET:
            field_dict["BranchName"] = branch_name
        if dock_id is not UNSET:
            field_dict["DockId"] = dock_id
        if process_id is not UNSET:
            field_dict["ProcessId"] = process_id
        if pr_url is not UNSET:
            field_dict["PrUrl"] = pr_url
        if commit_hash is not UNSET:
            field_dict["CommitHash"] = commit_hash
        if failure_reason is not UNSET:
            field_dict["FailureReason"] = failure_reason
        if failure_kind is not UNSET:
            field_dict["FailureKind"] = failure_kind
        if review_comment is not UNSET:
            field_dict["ReviewComment"] = review_comment
        if reviewed_by_user_id is not UNSET:
            field_dict["ReviewedByUserId"] = reviewed_by_user_id
        if review_requested_utc is not UNSET:
            field_dict["ReviewRequestedUtc"] = review_requested_utc
        if review_deadline_utc is not UNSET:
            field_dict["ReviewDeadlineUtc"] = review_deadline_utc
        if reviewed_utc is not UNSET:
            field_dict["ReviewedUtc"] = reviewed_utc
        if started_utc is not UNSET:
            field_dict["StartedUtc"] = started_utc
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc
        if total_runtime_ms is not UNSET:
            field_dict["TotalRuntimeMs"] = total_runtime_ms

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        title = d.pop("Title")

        status = MissionStatusEnum(d.pop("Status"))

        priority = d.pop("Priority")

        branch_strategy = MissionBranchStrategyEnum(d.pop("BranchStrategy"))

        depth = d.pop("Depth")

        wait_for_voyage_workers = d.pop("WaitForVoyageWorkers")

        is_evaluation = d.pop("IsEvaluation")

        requires_review = d.pop("RequiresReview")

        review_deny_action = ReviewDenyActionEnum(d.pop("ReviewDenyAction"))

        description_length = d.pop("DescriptionLength")

        diff_snapshot_length = d.pop("DiffSnapshotLength")

        agent_output_length = d.pop("AgentOutputLength")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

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

        def _parse_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_id = _parse_voyage_id(d.pop("VoyageId", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

        def _parse_parent_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        parent_mission_id = _parse_parent_mission_id(d.pop("ParentMissionId", UNSET))

        def _parse_ready_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                ready_utc_type_0 = datetime.datetime.fromisoformat(data)

                return ready_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        ready_utc = _parse_ready_utc(d.pop("ReadyUtc", UNSET))

        def _parse_assigned_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                assigned_utc_type_0 = datetime.datetime.fromisoformat(data)

                return assigned_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        assigned_utc = _parse_assigned_utc(d.pop("AssignedUtc", UNSET))

        def _parse_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_name = _parse_employee_name(d.pop("EmployeeName", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_duty(data: object) -> DutyEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                duty_type_0 = DutyEnum(data)

                return duty_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(DutyEnum | None | Unset, data)

        duty = _parse_duty(d.pop("Duty", UNSET))

        def _parse_depends_on_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        depends_on_mission_id = _parse_depends_on_mission_id(d.pop("DependsOnMissionId", UNSET))

        def _parse_branch_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        branch_name = _parse_branch_name(d.pop("BranchName", UNSET))

        def _parse_dock_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        dock_id = _parse_dock_id(d.pop("DockId", UNSET))

        def _parse_process_id(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        process_id = _parse_process_id(d.pop("ProcessId", UNSET))

        def _parse_pr_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        pr_url = _parse_pr_url(d.pop("PrUrl", UNSET))

        def _parse_commit_hash(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        commit_hash = _parse_commit_hash(d.pop("CommitHash", UNSET))

        def _parse_failure_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        failure_reason = _parse_failure_reason(d.pop("FailureReason", UNSET))

        def _parse_failure_kind(data: object) -> MissionFailureKindEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                failure_kind_type_0 = MissionFailureKindEnum(data)

                return failure_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MissionFailureKindEnum | None | Unset, data)

        failure_kind = _parse_failure_kind(d.pop("FailureKind", UNSET))

        def _parse_review_comment(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        review_comment = _parse_review_comment(d.pop("ReviewComment", UNSET))

        def _parse_reviewed_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reviewed_by_user_id = _parse_reviewed_by_user_id(d.pop("ReviewedByUserId", UNSET))

        def _parse_review_requested_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                review_requested_utc_type_0 = datetime.datetime.fromisoformat(data)

                return review_requested_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        review_requested_utc = _parse_review_requested_utc(d.pop("ReviewRequestedUtc", UNSET))

        def _parse_review_deadline_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                review_deadline_utc_type_0 = datetime.datetime.fromisoformat(data)

                return review_deadline_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        review_deadline_utc = _parse_review_deadline_utc(d.pop("ReviewDeadlineUtc", UNSET))

        def _parse_reviewed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                reviewed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return reviewed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        reviewed_utc = _parse_reviewed_utc(d.pop("ReviewedUtc", UNSET))

        def _parse_started_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                started_utc_type_0 = datetime.datetime.fromisoformat(data)

                return started_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        started_utc = _parse_started_utc(d.pop("StartedUtc", UNSET))

        def _parse_completed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                completed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return completed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        completed_utc = _parse_completed_utc(d.pop("CompletedUtc", UNSET))

        def _parse_total_runtime_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        total_runtime_ms = _parse_total_runtime_ms(d.pop("TotalRuntimeMs", UNSET))

        mission_summary = cls(
            id=id,
            title=title,
            status=status,
            priority=priority,
            branch_strategy=branch_strategy,
            depth=depth,
            wait_for_voyage_workers=wait_for_voyage_workers,
            is_evaluation=is_evaluation,
            requires_review=requires_review,
            review_deny_action=review_deny_action,
            description_length=description_length,
            diff_snapshot_length=diff_snapshot_length,
            agent_output_length=agent_output_length,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            voyage_id=voyage_id,
            vessel_id=vessel_id,
            captain_id=captain_id,
            parent_mission_id=parent_mission_id,
            ready_utc=ready_utc,
            assigned_utc=assigned_utc,
            employee_name=employee_name,
            employee_id=employee_id,
            duty=duty,
            depends_on_mission_id=depends_on_mission_id,
            branch_name=branch_name,
            dock_id=dock_id,
            process_id=process_id,
            pr_url=pr_url,
            commit_hash=commit_hash,
            failure_reason=failure_reason,
            failure_kind=failure_kind,
            review_comment=review_comment,
            reviewed_by_user_id=reviewed_by_user_id,
            review_requested_utc=review_requested_utc,
            review_deadline_utc=review_deadline_utc,
            reviewed_utc=reviewed_utc,
            started_utc=started_utc,
            completed_utc=completed_utc,
            total_runtime_ms=total_runtime_ms,
        )

        mission_summary.additional_properties = d
        return mission_summary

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
