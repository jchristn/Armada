from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..models.failure_cause_enum import FailureCauseEnum
from ..models.failure_cause_source_enum import FailureCauseSourceEnum
from ..models.stage_disposition_enum import StageDispositionEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="StageOutcomeQuery")

_WIRE_NAMES = camel_names(
    "TenantId",
    "MissionId",
    "VoyageId",
    "VesselId",
    "CaptainId",
    "Employee",
    "Duty",
    "Model",
    "SuspectedCause",
    "CauseSource",
    "Disposition",
    "IsEvaluation",
    "FromUtc",
    "ToUtc",
    "MaxResults",
    "Skip",
    "ContinuationToken",
)


@_attrs_define
class StageOutcomeQuery:
    """
    Attributes:
        tenant_id (None | str | Unset):
        mission_id (None | str | Unset):
        voyage_id (None | str | Unset):
        vessel_id (None | str | Unset):
        captain_id (None | str | Unset):
        employee (None | str | Unset):
        duty (DutyEnum | None | Unset):
        model (None | str | Unset):
        suspected_cause (FailureCauseEnum | None | Unset):
        cause_source (FailureCauseSourceEnum | None | Unset):
        disposition (None | StageDispositionEnum | Unset):
        is_evaluation (bool | None | Unset):
        from_utc (datetime.datetime | None | Unset):
        to_utc (datetime.datetime | None | Unset):
        max_results (int | None | Unset):
        skip (int | None | Unset):
        continuation_token (None | str | Unset):
    """

    tenant_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    employee: None | str | Unset = UNSET
    duty: DutyEnum | None | Unset = UNSET
    model: None | str | Unset = UNSET
    suspected_cause: FailureCauseEnum | None | Unset = UNSET
    cause_source: FailureCauseSourceEnum | None | Unset = UNSET
    disposition: None | StageDispositionEnum | Unset = UNSET
    is_evaluation: bool | None | Unset = UNSET
    from_utc: datetime.datetime | None | Unset = UNSET
    to_utc: datetime.datetime | None | Unset = UNSET
    max_results: int | None | Unset = UNSET
    skip: int | None | Unset = UNSET
    continuation_token: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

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

        employee: None | str | Unset
        if isinstance(self.employee, Unset):
            employee = UNSET
        else:
            employee = self.employee

        duty: None | str | Unset
        if isinstance(self.duty, Unset):
            duty = UNSET
        elif isinstance(self.duty, DutyEnum):
            duty = self.duty.value
        else:
            duty = self.duty

        model: None | str | Unset
        if isinstance(self.model, Unset):
            model = UNSET
        else:
            model = self.model

        suspected_cause: None | str | Unset
        if isinstance(self.suspected_cause, Unset):
            suspected_cause = UNSET
        elif isinstance(self.suspected_cause, FailureCauseEnum):
            suspected_cause = self.suspected_cause.value
        else:
            suspected_cause = self.suspected_cause

        cause_source: None | str | Unset
        if isinstance(self.cause_source, Unset):
            cause_source = UNSET
        elif isinstance(self.cause_source, FailureCauseSourceEnum):
            cause_source = self.cause_source.value
        else:
            cause_source = self.cause_source

        disposition: None | str | Unset
        if isinstance(self.disposition, Unset):
            disposition = UNSET
        elif isinstance(self.disposition, StageDispositionEnum):
            disposition = self.disposition.value
        else:
            disposition = self.disposition

        is_evaluation: bool | None | Unset
        if isinstance(self.is_evaluation, Unset):
            is_evaluation = UNSET
        else:
            is_evaluation = self.is_evaluation

        from_utc: None | str | Unset
        if isinstance(self.from_utc, Unset):
            from_utc = UNSET
        elif isinstance(self.from_utc, datetime.datetime):
            from_utc = utc_text(self.from_utc)
        else:
            from_utc = self.from_utc

        to_utc: None | str | Unset
        if isinstance(self.to_utc, Unset):
            to_utc = UNSET
        elif isinstance(self.to_utc, datetime.datetime):
            to_utc = utc_text(self.to_utc)
        else:
            to_utc = self.to_utc

        max_results: int | None | Unset
        if isinstance(self.max_results, Unset):
            max_results = UNSET
        else:
            max_results = self.max_results

        skip: int | None | Unset
        if isinstance(self.skip, Unset):
            skip = UNSET
        else:
            skip = self.skip

        continuation_token: None | str | Unset
        if isinstance(self.continuation_token, Unset):
            continuation_token = UNSET
        else:
            continuation_token = self.continuation_token

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if employee is not UNSET:
            field_dict["Employee"] = employee
        if duty is not UNSET:
            field_dict["Duty"] = duty
        if model is not UNSET:
            field_dict["Model"] = model
        if suspected_cause is not UNSET:
            field_dict["SuspectedCause"] = suspected_cause
        if cause_source is not UNSET:
            field_dict["CauseSource"] = cause_source
        if disposition is not UNSET:
            field_dict["Disposition"] = disposition
        if is_evaluation is not UNSET:
            field_dict["IsEvaluation"] = is_evaluation
        if from_utc is not UNSET:
            field_dict["FromUtc"] = from_utc
        if to_utc is not UNSET:
            field_dict["ToUtc"] = to_utc
        if max_results is not UNSET:
            field_dict["MaxResults"] = max_results
        if skip is not UNSET:
            field_dict["Skip"] = skip
        if continuation_token is not UNSET:
            field_dict["ContinuationToken"] = continuation_token

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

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

        def _parse_employee(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee = _parse_employee(d.pop("Employee", UNSET))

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

        def _parse_model(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model = _parse_model(d.pop("Model", UNSET))

        def _parse_suspected_cause(data: object) -> FailureCauseEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                suspected_cause_type_0 = FailureCauseEnum(data)

                return suspected_cause_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(FailureCauseEnum | None | Unset, data)

        suspected_cause = _parse_suspected_cause(d.pop("SuspectedCause", UNSET))

        def _parse_cause_source(data: object) -> FailureCauseSourceEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                cause_source_type_0 = FailureCauseSourceEnum(data)

                return cause_source_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(FailureCauseSourceEnum | None | Unset, data)

        cause_source = _parse_cause_source(d.pop("CauseSource", UNSET))

        def _parse_disposition(data: object) -> None | StageDispositionEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                disposition_type_0 = StageDispositionEnum(data)

                return disposition_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | StageDispositionEnum | Unset, data)

        disposition = _parse_disposition(d.pop("Disposition", UNSET))

        def _parse_is_evaluation(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        is_evaluation = _parse_is_evaluation(d.pop("IsEvaluation", UNSET))

        def _parse_from_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                from_utc_type_0 = datetime.datetime.fromisoformat(data)

                return from_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        from_utc = _parse_from_utc(d.pop("FromUtc", UNSET))

        def _parse_to_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                to_utc_type_0 = datetime.datetime.fromisoformat(data)

                return to_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        to_utc = _parse_to_utc(d.pop("ToUtc", UNSET))

        def _parse_max_results(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_results = _parse_max_results(d.pop("MaxResults", UNSET))

        def _parse_skip(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        skip = _parse_skip(d.pop("Skip", UNSET))

        def _parse_continuation_token(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        continuation_token = _parse_continuation_token(d.pop("ContinuationToken", UNSET))

        stage_outcome_query = cls(
            tenant_id=tenant_id,
            mission_id=mission_id,
            voyage_id=voyage_id,
            vessel_id=vessel_id,
            captain_id=captain_id,
            employee=employee,
            duty=duty,
            model=model,
            suspected_cause=suspected_cause,
            cause_source=cause_source,
            disposition=disposition,
            is_evaluation=is_evaluation,
            from_utc=from_utc,
            to_utc=to_utc,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        )

        stage_outcome_query.additional_properties = d
        return stage_outcome_query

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
