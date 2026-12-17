from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.battery_grader_type_enum import BatteryGraderTypeEnum
from ..models.battery_task_outcome_enum import BatteryTaskOutcomeEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.battery_grade_details import BatteryGradeDetails


T = TypeVar("T", bound="BatteryTaskResult")

_WIRE_NAMES = camel_names(
    "Id",
    "RunId",
    "PackId",
    "PackVersion",
    "TaskId",
    "Grader",
    "Attempt",
    "Outcome",
    "Details",
    "DurationMs",
    "CreatedUtc",
    "TenantId",
    "TaskTitle",
    "EmployeeName",
    "EmployeeId",
    "Score",
    "Summary",
    "Reason",
    "Output",
    "VesselId",
    "VoyageId",
    "MissionId",
    "MissionStatus",
    "FixtureCommit",
    "CompletedUtc",
)


@_attrs_define
class BatteryTaskResult:
    """
    Attributes:
        id (str):
        run_id (str):
        pack_id (str):
        pack_version (int):
        task_id (str):
        grader (BatteryGraderTypeEnum):
        attempt (int):
        outcome (BatteryTaskOutcomeEnum):
        details (BatteryGradeDetails):
        duration_ms (int):
        created_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        task_title (None | str | Unset):
        employee_name (None | str | Unset):
        employee_id (None | str | Unset):
        score (float | None | Unset):
        summary (None | str | Unset):
        reason (None | str | Unset):
        output (None | str | Unset):
        vessel_id (None | str | Unset):
        voyage_id (None | str | Unset):
        mission_id (None | str | Unset):
        mission_status (None | str | Unset):
        fixture_commit (None | str | Unset):
        completed_utc (datetime.datetime | None | Unset):
    """

    id: str
    run_id: str
    pack_id: str
    pack_version: int
    task_id: str
    grader: BatteryGraderTypeEnum
    attempt: int
    outcome: BatteryTaskOutcomeEnum
    details: BatteryGradeDetails
    duration_ms: int
    created_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    task_title: None | str | Unset = UNSET
    employee_name: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    score: float | None | Unset = UNSET
    summary: None | str | Unset = UNSET
    reason: None | str | Unset = UNSET
    output: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    mission_status: None | str | Unset = UNSET
    fixture_commit: None | str | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        run_id = self.run_id

        pack_id = self.pack_id

        pack_version = self.pack_version

        task_id = self.task_id

        grader = self.grader.value

        attempt = self.attempt

        outcome = self.outcome.value

        details = self.details.to_dict()

        duration_ms = self.duration_ms

        created_utc = utc_text(self.created_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        task_title: None | str | Unset
        if isinstance(self.task_title, Unset):
            task_title = UNSET
        else:
            task_title = self.task_title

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

        score: float | None | Unset
        if isinstance(self.score, Unset):
            score = UNSET
        else:
            score = self.score

        summary: None | str | Unset
        if isinstance(self.summary, Unset):
            summary = UNSET
        else:
            summary = self.summary

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        output: None | str | Unset
        if isinstance(self.output, Unset):
            output = UNSET
        else:
            output = self.output

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        voyage_id: None | str | Unset
        if isinstance(self.voyage_id, Unset):
            voyage_id = UNSET
        else:
            voyage_id = self.voyage_id

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        mission_status: None | str | Unset
        if isinstance(self.mission_status, Unset):
            mission_status = UNSET
        else:
            mission_status = self.mission_status

        fixture_commit: None | str | Unset
        if isinstance(self.fixture_commit, Unset):
            fixture_commit = UNSET
        else:
            fixture_commit = self.fixture_commit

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
                "RunId": run_id,
                "PackId": pack_id,
                "PackVersion": pack_version,
                "TaskId": task_id,
                "Grader": grader,
                "Attempt": attempt,
                "Outcome": outcome,
                "Details": details,
                "DurationMs": duration_ms,
                "CreatedUtc": created_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if task_title is not UNSET:
            field_dict["TaskTitle"] = task_title
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if score is not UNSET:
            field_dict["Score"] = score
        if summary is not UNSET:
            field_dict["Summary"] = summary
        if reason is not UNSET:
            field_dict["Reason"] = reason
        if output is not UNSET:
            field_dict["Output"] = output
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if mission_status is not UNSET:
            field_dict["MissionStatus"] = mission_status
        if fixture_commit is not UNSET:
            field_dict["FixtureCommit"] = fixture_commit
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.battery_grade_details import BatteryGradeDetails  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        run_id = d.pop("RunId")

        pack_id = d.pop("PackId")

        pack_version = d.pop("PackVersion")

        task_id = d.pop("TaskId")

        grader = BatteryGraderTypeEnum(d.pop("Grader"))

        attempt = d.pop("Attempt")

        outcome = BatteryTaskOutcomeEnum(d.pop("Outcome"))

        details = BatteryGradeDetails.from_dict(d.pop("Details"))

        duration_ms = d.pop("DurationMs")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_task_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        task_title = _parse_task_title(d.pop("TaskTitle", UNSET))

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

        def _parse_score(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        score = _parse_score(d.pop("Score", UNSET))

        def _parse_summary(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        summary = _parse_summary(d.pop("Summary", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        def _parse_output(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        output = _parse_output(d.pop("Output", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_id = _parse_voyage_id(d.pop("VoyageId", UNSET))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_mission_status(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_status = _parse_mission_status(d.pop("MissionStatus", UNSET))

        def _parse_fixture_commit(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        fixture_commit = _parse_fixture_commit(d.pop("FixtureCommit", UNSET))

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

        battery_task_result = cls(
            id=id,
            run_id=run_id,
            pack_id=pack_id,
            pack_version=pack_version,
            task_id=task_id,
            grader=grader,
            attempt=attempt,
            outcome=outcome,
            details=details,
            duration_ms=duration_ms,
            created_utc=created_utc,
            tenant_id=tenant_id,
            task_title=task_title,
            employee_name=employee_name,
            employee_id=employee_id,
            score=score,
            summary=summary,
            reason=reason,
            output=output,
            vessel_id=vessel_id,
            voyage_id=voyage_id,
            mission_id=mission_id,
            mission_status=mission_status,
            fixture_commit=fixture_commit,
            completed_utc=completed_utc,
        )

        battery_task_result.additional_properties = d
        return battery_task_result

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
