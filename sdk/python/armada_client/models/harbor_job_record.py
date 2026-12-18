from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..models.harbor_job_kind_enum import HarborJobKindEnum
from ..models.harbor_job_outcome_enum import HarborJobOutcomeEnum
from ..models.work_trigger_kind_enum import WorkTriggerKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="HarborJobRecord")

_WIRE_NAMES = camel_names(
    "Id",
    "JobId",
    "HarborId",
    "Kind",
    "Runtime",
    "LaunchedUtc",
    "Outcome",
    "StopRequested",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "Model",
    "MissionId",
    "CaptainId",
    "StartedUtc",
    "FirstOutputUtc",
    "EndedUtc",
    "TimeToFirstOutputMs",
    "DurationMs",
    "ExitCode",
    "EmployeeId",
    "RevisionId",
    "ExecutiveId",
    "LineageId",
    "ObjectiveId",
    "Duty",
    "TriggerKind",
    "LoginId",
)


@_attrs_define
class HarborJobRecord:
    """
    Attributes:
        id (str):
        job_id (str):
        harbor_id (str):
        kind (HarborJobKindEnum):
        runtime (str):
        launched_utc (datetime.datetime):
        outcome (HarborJobOutcomeEnum):
        stop_requested (bool):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        model (None | str | Unset):
        mission_id (None | str | Unset):
        captain_id (None | str | Unset):
        started_utc (datetime.datetime | None | Unset):
        first_output_utc (datetime.datetime | None | Unset):
        ended_utc (datetime.datetime | None | Unset):
        time_to_first_output_ms (int | None | Unset):
        duration_ms (int | None | Unset):
        exit_code (int | None | Unset):
        employee_id (None | str | Unset):
        revision_id (None | str | Unset):
        executive_id (None | str | Unset):
        lineage_id (None | str | Unset):
        objective_id (None | str | Unset):
        duty (DutyEnum | None | Unset):
        trigger_kind (None | Unset | WorkTriggerKindEnum):
        login_id (None | str | Unset):
    """

    id: str
    job_id: str
    harbor_id: str
    kind: HarborJobKindEnum
    runtime: str
    launched_utc: datetime.datetime
    outcome: HarborJobOutcomeEnum
    stop_requested: bool
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    model: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    started_utc: datetime.datetime | None | Unset = UNSET
    first_output_utc: datetime.datetime | None | Unset = UNSET
    ended_utc: datetime.datetime | None | Unset = UNSET
    time_to_first_output_ms: int | None | Unset = UNSET
    duration_ms: int | None | Unset = UNSET
    exit_code: int | None | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    revision_id: None | str | Unset = UNSET
    executive_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    objective_id: None | str | Unset = UNSET
    duty: DutyEnum | None | Unset = UNSET
    trigger_kind: None | Unset | WorkTriggerKindEnum = UNSET
    login_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        job_id = self.job_id

        harbor_id = self.harbor_id

        kind = self.kind.value

        runtime = self.runtime

        launched_utc = utc_text(self.launched_utc)

        outcome = self.outcome.value

        stop_requested = self.stop_requested

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        model: None | str | Unset
        if isinstance(self.model, Unset):
            model = UNSET
        else:
            model = self.model

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

        started_utc: None | str | Unset
        if isinstance(self.started_utc, Unset):
            started_utc = UNSET
        elif isinstance(self.started_utc, datetime.datetime):
            started_utc = utc_text(self.started_utc)
        else:
            started_utc = self.started_utc

        first_output_utc: None | str | Unset
        if isinstance(self.first_output_utc, Unset):
            first_output_utc = UNSET
        elif isinstance(self.first_output_utc, datetime.datetime):
            first_output_utc = utc_text(self.first_output_utc)
        else:
            first_output_utc = self.first_output_utc

        ended_utc: None | str | Unset
        if isinstance(self.ended_utc, Unset):
            ended_utc = UNSET
        elif isinstance(self.ended_utc, datetime.datetime):
            ended_utc = utc_text(self.ended_utc)
        else:
            ended_utc = self.ended_utc

        time_to_first_output_ms: int | None | Unset
        if isinstance(self.time_to_first_output_ms, Unset):
            time_to_first_output_ms = UNSET
        else:
            time_to_first_output_ms = self.time_to_first_output_ms

        duration_ms: int | None | Unset
        if isinstance(self.duration_ms, Unset):
            duration_ms = UNSET
        else:
            duration_ms = self.duration_ms

        exit_code: int | None | Unset
        if isinstance(self.exit_code, Unset):
            exit_code = UNSET
        else:
            exit_code = self.exit_code

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        revision_id: None | str | Unset
        if isinstance(self.revision_id, Unset):
            revision_id = UNSET
        else:
            revision_id = self.revision_id

        executive_id: None | str | Unset
        if isinstance(self.executive_id, Unset):
            executive_id = UNSET
        else:
            executive_id = self.executive_id

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        objective_id: None | str | Unset
        if isinstance(self.objective_id, Unset):
            objective_id = UNSET
        else:
            objective_id = self.objective_id

        duty: None | str | Unset
        if isinstance(self.duty, Unset):
            duty = UNSET
        elif isinstance(self.duty, DutyEnum):
            duty = self.duty.value
        else:
            duty = self.duty

        trigger_kind: None | str | Unset
        if isinstance(self.trigger_kind, Unset):
            trigger_kind = UNSET
        elif isinstance(self.trigger_kind, WorkTriggerKindEnum):
            trigger_kind = self.trigger_kind.value
        else:
            trigger_kind = self.trigger_kind

        login_id: None | str | Unset
        if isinstance(self.login_id, Unset):
            login_id = UNSET
        else:
            login_id = self.login_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "JobId": job_id,
                "HarborId": harbor_id,
                "Kind": kind,
                "Runtime": runtime,
                "LaunchedUtc": launched_utc,
                "Outcome": outcome,
                "StopRequested": stop_requested,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if model is not UNSET:
            field_dict["Model"] = model
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if started_utc is not UNSET:
            field_dict["StartedUtc"] = started_utc
        if first_output_utc is not UNSET:
            field_dict["FirstOutputUtc"] = first_output_utc
        if ended_utc is not UNSET:
            field_dict["EndedUtc"] = ended_utc
        if time_to_first_output_ms is not UNSET:
            field_dict["TimeToFirstOutputMs"] = time_to_first_output_ms
        if duration_ms is not UNSET:
            field_dict["DurationMs"] = duration_ms
        if exit_code is not UNSET:
            field_dict["ExitCode"] = exit_code
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if revision_id is not UNSET:
            field_dict["RevisionId"] = revision_id
        if executive_id is not UNSET:
            field_dict["ExecutiveId"] = executive_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if objective_id is not UNSET:
            field_dict["ObjectiveId"] = objective_id
        if duty is not UNSET:
            field_dict["Duty"] = duty
        if trigger_kind is not UNSET:
            field_dict["TriggerKind"] = trigger_kind
        if login_id is not UNSET:
            field_dict["LoginId"] = login_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        job_id = d.pop("JobId")

        harbor_id = d.pop("HarborId")

        kind = HarborJobKindEnum(d.pop("Kind"))

        runtime = d.pop("Runtime")

        launched_utc = datetime.datetime.fromisoformat(d.pop("LaunchedUtc"))

        outcome = HarborJobOutcomeEnum(d.pop("Outcome"))

        stop_requested = d.pop("StopRequested")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_model(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model = _parse_model(d.pop("Model", UNSET))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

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

        def _parse_first_output_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                first_output_utc_type_0 = datetime.datetime.fromisoformat(data)

                return first_output_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        first_output_utc = _parse_first_output_utc(d.pop("FirstOutputUtc", UNSET))

        def _parse_ended_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                ended_utc_type_0 = datetime.datetime.fromisoformat(data)

                return ended_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        ended_utc = _parse_ended_utc(d.pop("EndedUtc", UNSET))

        def _parse_time_to_first_output_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        time_to_first_output_ms = _parse_time_to_first_output_ms(d.pop("TimeToFirstOutputMs", UNSET))

        def _parse_duration_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        duration_ms = _parse_duration_ms(d.pop("DurationMs", UNSET))

        def _parse_exit_code(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        exit_code = _parse_exit_code(d.pop("ExitCode", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_revision_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        revision_id = _parse_revision_id(d.pop("RevisionId", UNSET))

        def _parse_executive_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        executive_id = _parse_executive_id(d.pop("ExecutiveId", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_objective_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        objective_id = _parse_objective_id(d.pop("ObjectiveId", UNSET))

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

        def _parse_trigger_kind(data: object) -> None | Unset | WorkTriggerKindEnum:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                trigger_kind_type_0 = WorkTriggerKindEnum(data)

                return trigger_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | WorkTriggerKindEnum, data)

        trigger_kind = _parse_trigger_kind(d.pop("TriggerKind", UNSET))

        def _parse_login_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        login_id = _parse_login_id(d.pop("LoginId", UNSET))

        harbor_job_record = cls(
            id=id,
            job_id=job_id,
            harbor_id=harbor_id,
            kind=kind,
            runtime=runtime,
            launched_utc=launched_utc,
            outcome=outcome,
            stop_requested=stop_requested,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            model=model,
            mission_id=mission_id,
            captain_id=captain_id,
            started_utc=started_utc,
            first_output_utc=first_output_utc,
            ended_utc=ended_utc,
            time_to_first_output_ms=time_to_first_output_ms,
            duration_ms=duration_ms,
            exit_code=exit_code,
            employee_id=employee_id,
            revision_id=revision_id,
            executive_id=executive_id,
            lineage_id=lineage_id,
            objective_id=objective_id,
            duty=duty,
            trigger_kind=trigger_kind,
            login_id=login_id,
        )

        harbor_job_record.additional_properties = d
        return harbor_job_record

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
