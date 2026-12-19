from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..models.trigger_fire_outcome_enum import TriggerFireOutcomeEnum
from ..models.trigger_fire_result_enum import TriggerFireResultEnum
from ..models.trigger_kind_enum import TriggerKindEnum
from ..models.trigger_start_kind_enum import TriggerStartKindEnum
from ..models.work_trigger_kind_enum import WorkTriggerKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="TriggerFire")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "TriggerId",
    "Kind",
    "Outcome",
    "IsTest",
    "PayloadBytes",
    "CreatedUtc",
    "Result",
    "ResultMessage",
    "StartedKind",
    "StartedId",
    "BatchFireId",
    "DeliveryId",
    "EventName",
    "Action",
    "SourceId",
    "Summary",
    "Payload",
    "DeliveredUtc",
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
class TriggerFire:
    """
    Attributes:
        id (str):
        tenant_id (str):
        trigger_id (str):
        kind (TriggerKindEnum):
        outcome (TriggerFireOutcomeEnum):
        is_test (bool):
        payload_bytes (int):
        created_utc (datetime.datetime):
        result (None | TriggerFireResultEnum | Unset):
        result_message (None | str | Unset):
        started_kind (None | TriggerStartKindEnum | Unset):
        started_id (None | str | Unset):
        batch_fire_id (None | str | Unset):
        delivery_id (None | str | Unset):
        event_name (None | str | Unset):
        action (None | str | Unset):
        source_id (None | str | Unset):
        summary (None | str | Unset):
        payload (None | str | Unset):
        delivered_utc (datetime.datetime | None | Unset):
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
    tenant_id: str
    trigger_id: str
    kind: TriggerKindEnum
    outcome: TriggerFireOutcomeEnum
    is_test: bool
    payload_bytes: int
    created_utc: datetime.datetime
    result: None | TriggerFireResultEnum | Unset = UNSET
    result_message: None | str | Unset = UNSET
    started_kind: None | TriggerStartKindEnum | Unset = UNSET
    started_id: None | str | Unset = UNSET
    batch_fire_id: None | str | Unset = UNSET
    delivery_id: None | str | Unset = UNSET
    event_name: None | str | Unset = UNSET
    action: None | str | Unset = UNSET
    source_id: None | str | Unset = UNSET
    summary: None | str | Unset = UNSET
    payload: None | str | Unset = UNSET
    delivered_utc: datetime.datetime | None | Unset = UNSET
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

        tenant_id = self.tenant_id

        trigger_id = self.trigger_id

        kind = self.kind.value

        outcome = self.outcome.value

        is_test = self.is_test

        payload_bytes = self.payload_bytes

        created_utc = utc_text(self.created_utc)

        result: None | str | Unset
        if isinstance(self.result, Unset):
            result = UNSET
        elif isinstance(self.result, TriggerFireResultEnum):
            result = self.result.value
        else:
            result = self.result

        result_message: None | str | Unset
        if isinstance(self.result_message, Unset):
            result_message = UNSET
        else:
            result_message = self.result_message

        started_kind: None | str | Unset
        if isinstance(self.started_kind, Unset):
            started_kind = UNSET
        elif isinstance(self.started_kind, TriggerStartKindEnum):
            started_kind = self.started_kind.value
        else:
            started_kind = self.started_kind

        started_id: None | str | Unset
        if isinstance(self.started_id, Unset):
            started_id = UNSET
        else:
            started_id = self.started_id

        batch_fire_id: None | str | Unset
        if isinstance(self.batch_fire_id, Unset):
            batch_fire_id = UNSET
        else:
            batch_fire_id = self.batch_fire_id

        delivery_id: None | str | Unset
        if isinstance(self.delivery_id, Unset):
            delivery_id = UNSET
        else:
            delivery_id = self.delivery_id

        event_name: None | str | Unset
        if isinstance(self.event_name, Unset):
            event_name = UNSET
        else:
            event_name = self.event_name

        action: None | str | Unset
        if isinstance(self.action, Unset):
            action = UNSET
        else:
            action = self.action

        source_id: None | str | Unset
        if isinstance(self.source_id, Unset):
            source_id = UNSET
        else:
            source_id = self.source_id

        summary: None | str | Unset
        if isinstance(self.summary, Unset):
            summary = UNSET
        else:
            summary = self.summary

        payload: None | str | Unset
        if isinstance(self.payload, Unset):
            payload = UNSET
        else:
            payload = self.payload

        delivered_utc: None | str | Unset
        if isinstance(self.delivered_utc, Unset):
            delivered_utc = UNSET
        elif isinstance(self.delivered_utc, datetime.datetime):
            delivered_utc = utc_text(self.delivered_utc)
        else:
            delivered_utc = self.delivered_utc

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
                "TenantId": tenant_id,
                "TriggerId": trigger_id,
                "Kind": kind,
                "Outcome": outcome,
                "IsTest": is_test,
                "PayloadBytes": payload_bytes,
                "CreatedUtc": created_utc,
            }
        )
        if result is not UNSET:
            field_dict["Result"] = result
        if result_message is not UNSET:
            field_dict["ResultMessage"] = result_message
        if started_kind is not UNSET:
            field_dict["StartedKind"] = started_kind
        if started_id is not UNSET:
            field_dict["StartedId"] = started_id
        if batch_fire_id is not UNSET:
            field_dict["BatchFireId"] = batch_fire_id
        if delivery_id is not UNSET:
            field_dict["DeliveryId"] = delivery_id
        if event_name is not UNSET:
            field_dict["EventName"] = event_name
        if action is not UNSET:
            field_dict["Action"] = action
        if source_id is not UNSET:
            field_dict["SourceId"] = source_id
        if summary is not UNSET:
            field_dict["Summary"] = summary
        if payload is not UNSET:
            field_dict["Payload"] = payload
        if delivered_utc is not UNSET:
            field_dict["DeliveredUtc"] = delivered_utc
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

        tenant_id = d.pop("TenantId")

        trigger_id = d.pop("TriggerId")

        kind = TriggerKindEnum(d.pop("Kind"))

        outcome = TriggerFireOutcomeEnum(d.pop("Outcome"))

        is_test = d.pop("IsTest")

        payload_bytes = d.pop("PayloadBytes")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_result(data: object) -> None | TriggerFireResultEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                result_type_0 = TriggerFireResultEnum(data)

                return result_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | TriggerFireResultEnum | Unset, data)

        result = _parse_result(d.pop("Result", UNSET))

        def _parse_result_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        result_message = _parse_result_message(d.pop("ResultMessage", UNSET))

        def _parse_started_kind(data: object) -> None | TriggerStartKindEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                started_kind_type_0 = TriggerStartKindEnum(data)

                return started_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | TriggerStartKindEnum | Unset, data)

        started_kind = _parse_started_kind(d.pop("StartedKind", UNSET))

        def _parse_started_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        started_id = _parse_started_id(d.pop("StartedId", UNSET))

        def _parse_batch_fire_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        batch_fire_id = _parse_batch_fire_id(d.pop("BatchFireId", UNSET))

        def _parse_delivery_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        delivery_id = _parse_delivery_id(d.pop("DeliveryId", UNSET))

        def _parse_event_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        event_name = _parse_event_name(d.pop("EventName", UNSET))

        def _parse_action(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        action = _parse_action(d.pop("Action", UNSET))

        def _parse_source_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source_id = _parse_source_id(d.pop("SourceId", UNSET))

        def _parse_summary(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        summary = _parse_summary(d.pop("Summary", UNSET))

        def _parse_payload(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        payload = _parse_payload(d.pop("Payload", UNSET))

        def _parse_delivered_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                delivered_utc_type_0 = datetime.datetime.fromisoformat(data)

                return delivered_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        delivered_utc = _parse_delivered_utc(d.pop("DeliveredUtc", UNSET))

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

        trigger_fire = cls(
            id=id,
            tenant_id=tenant_id,
            trigger_id=trigger_id,
            kind=kind,
            outcome=outcome,
            is_test=is_test,
            payload_bytes=payload_bytes,
            created_utc=created_utc,
            result=result,
            result_message=result_message,
            started_kind=started_kind,
            started_id=started_id,
            batch_fire_id=batch_fire_id,
            delivery_id=delivery_id,
            event_name=event_name,
            action=action,
            source_id=source_id,
            summary=summary,
            payload=payload,
            delivered_utc=delivered_utc,
            employee_id=employee_id,
            revision_id=revision_id,
            executive_id=executive_id,
            lineage_id=lineage_id,
            objective_id=objective_id,
            duty=duty,
            trigger_kind=trigger_kind,
            login_id=login_id,
        )

        trigger_fire.additional_properties = d
        return trigger_fire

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
