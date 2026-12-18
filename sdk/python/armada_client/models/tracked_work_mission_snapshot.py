from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="TrackedWorkMissionSnapshot")

_WIRE_NAMES = camel_names(
    "Id",
    "Title",
    "Status",
    "VoyageId",
    "VesselId",
    "EmployeeName",
    "CaptainId",
    "CaptainName",
    "PipelineStage",
    "BranchName",
    "CheckRunId",
    "CheckRunStatus",
    "MergeEntryId",
    "MergeQueueStatus",
    "MergeStatus",
    "PrUrl",
    "LandingOutcome",
    "FailureReason",
    "StartedUtc",
    "CompletedUtc",
)


@_attrs_define
class TrackedWorkMissionSnapshot:
    """
    Attributes:
        id (str):
        title (str):
        status (str):
        voyage_id (None | str | Unset):
        vessel_id (None | str | Unset):
        employee_name (None | str | Unset):
        captain_id (None | str | Unset):
        captain_name (None | str | Unset):
        pipeline_stage (None | str | Unset):
        branch_name (None | str | Unset):
        check_run_id (None | str | Unset):
        check_run_status (None | str | Unset):
        merge_entry_id (None | str | Unset):
        merge_queue_status (None | str | Unset):
        merge_status (None | str | Unset):
        pr_url (None | str | Unset):
        landing_outcome (None | str | Unset):
        failure_reason (None | str | Unset):
        started_utc (datetime.datetime | None | Unset):
        completed_utc (datetime.datetime | None | Unset):
    """

    id: str
    title: str
    status: str
    voyage_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    employee_name: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    captain_name: None | str | Unset = UNSET
    pipeline_stage: None | str | Unset = UNSET
    branch_name: None | str | Unset = UNSET
    check_run_id: None | str | Unset = UNSET
    check_run_status: None | str | Unset = UNSET
    merge_entry_id: None | str | Unset = UNSET
    merge_queue_status: None | str | Unset = UNSET
    merge_status: None | str | Unset = UNSET
    pr_url: None | str | Unset = UNSET
    landing_outcome: None | str | Unset = UNSET
    failure_reason: None | str | Unset = UNSET
    started_utc: datetime.datetime | None | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        title = self.title

        status = self.status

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

        employee_name: None | str | Unset
        if isinstance(self.employee_name, Unset):
            employee_name = UNSET
        else:
            employee_name = self.employee_name

        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

        captain_name: None | str | Unset
        if isinstance(self.captain_name, Unset):
            captain_name = UNSET
        else:
            captain_name = self.captain_name

        pipeline_stage: None | str | Unset
        if isinstance(self.pipeline_stage, Unset):
            pipeline_stage = UNSET
        else:
            pipeline_stage = self.pipeline_stage

        branch_name: None | str | Unset
        if isinstance(self.branch_name, Unset):
            branch_name = UNSET
        else:
            branch_name = self.branch_name

        check_run_id: None | str | Unset
        if isinstance(self.check_run_id, Unset):
            check_run_id = UNSET
        else:
            check_run_id = self.check_run_id

        check_run_status: None | str | Unset
        if isinstance(self.check_run_status, Unset):
            check_run_status = UNSET
        else:
            check_run_status = self.check_run_status

        merge_entry_id: None | str | Unset
        if isinstance(self.merge_entry_id, Unset):
            merge_entry_id = UNSET
        else:
            merge_entry_id = self.merge_entry_id

        merge_queue_status: None | str | Unset
        if isinstance(self.merge_queue_status, Unset):
            merge_queue_status = UNSET
        else:
            merge_queue_status = self.merge_queue_status

        merge_status: None | str | Unset
        if isinstance(self.merge_status, Unset):
            merge_status = UNSET
        else:
            merge_status = self.merge_status

        pr_url: None | str | Unset
        if isinstance(self.pr_url, Unset):
            pr_url = UNSET
        else:
            pr_url = self.pr_url

        landing_outcome: None | str | Unset
        if isinstance(self.landing_outcome, Unset):
            landing_outcome = UNSET
        else:
            landing_outcome = self.landing_outcome

        failure_reason: None | str | Unset
        if isinstance(self.failure_reason, Unset):
            failure_reason = UNSET
        else:
            failure_reason = self.failure_reason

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

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Title": title,
                "Status": status,
            }
        )
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if captain_name is not UNSET:
            field_dict["CaptainName"] = captain_name
        if pipeline_stage is not UNSET:
            field_dict["PipelineStage"] = pipeline_stage
        if branch_name is not UNSET:
            field_dict["BranchName"] = branch_name
        if check_run_id is not UNSET:
            field_dict["CheckRunId"] = check_run_id
        if check_run_status is not UNSET:
            field_dict["CheckRunStatus"] = check_run_status
        if merge_entry_id is not UNSET:
            field_dict["MergeEntryId"] = merge_entry_id
        if merge_queue_status is not UNSET:
            field_dict["MergeQueueStatus"] = merge_queue_status
        if merge_status is not UNSET:
            field_dict["MergeStatus"] = merge_status
        if pr_url is not UNSET:
            field_dict["PrUrl"] = pr_url
        if landing_outcome is not UNSET:
            field_dict["LandingOutcome"] = landing_outcome
        if failure_reason is not UNSET:
            field_dict["FailureReason"] = failure_reason
        if started_utc is not UNSET:
            field_dict["StartedUtc"] = started_utc
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        title = d.pop("Title")

        status = d.pop("Status")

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

        def _parse_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_name = _parse_employee_name(d.pop("EmployeeName", UNSET))

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

        def _parse_captain_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_name = _parse_captain_name(d.pop("CaptainName", UNSET))

        def _parse_pipeline_stage(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        pipeline_stage = _parse_pipeline_stage(d.pop("PipelineStage", UNSET))

        def _parse_branch_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        branch_name = _parse_branch_name(d.pop("BranchName", UNSET))

        def _parse_check_run_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        check_run_id = _parse_check_run_id(d.pop("CheckRunId", UNSET))

        def _parse_check_run_status(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        check_run_status = _parse_check_run_status(d.pop("CheckRunStatus", UNSET))

        def _parse_merge_entry_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        merge_entry_id = _parse_merge_entry_id(d.pop("MergeEntryId", UNSET))

        def _parse_merge_queue_status(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        merge_queue_status = _parse_merge_queue_status(d.pop("MergeQueueStatus", UNSET))

        def _parse_merge_status(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        merge_status = _parse_merge_status(d.pop("MergeStatus", UNSET))

        def _parse_pr_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        pr_url = _parse_pr_url(d.pop("PrUrl", UNSET))

        def _parse_landing_outcome(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        landing_outcome = _parse_landing_outcome(d.pop("LandingOutcome", UNSET))

        def _parse_failure_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        failure_reason = _parse_failure_reason(d.pop("FailureReason", UNSET))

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

        tracked_work_mission_snapshot = cls(
            id=id,
            title=title,
            status=status,
            voyage_id=voyage_id,
            vessel_id=vessel_id,
            employee_name=employee_name,
            captain_id=captain_id,
            captain_name=captain_name,
            pipeline_stage=pipeline_stage,
            branch_name=branch_name,
            check_run_id=check_run_id,
            check_run_status=check_run_status,
            merge_entry_id=merge_entry_id,
            merge_queue_status=merge_queue_status,
            merge_status=merge_status,
            pr_url=pr_url,
            landing_outcome=landing_outcome,
            failure_reason=failure_reason,
            started_utc=started_utc,
            completed_utc=completed_utc,
        )

        tracked_work_mission_snapshot.additional_properties = d
        return tracked_work_mission_snapshot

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
