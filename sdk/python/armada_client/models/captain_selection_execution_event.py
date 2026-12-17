from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="CaptainSelectionExecutionEvent")

_WIRE_NAMES = camel_names(
    "DecisionId",
    "ExecutionAttemptId",
    "EventKind",
    "OccurredUtc",
    "Id",
    "TenantId",
    "CreatedUtc",
    "LastUpdateUtc",
    "Active",
    "ActualProvider",
    "ActualModel",
    "ReportingSource",
    "FailureClassification",
    "UserId",
)


@_attrs_define
class CaptainSelectionExecutionEvent:
    """
    Attributes:
        decision_id (str):
        execution_attempt_id (str):
        event_kind (str):
        occurred_utc (datetime.datetime):
        id (str):
        tenant_id (str):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        active (bool):
        actual_provider (None | str | Unset):
        actual_model (None | str | Unset):
        reporting_source (None | str | Unset):
        failure_classification (None | str | Unset):
        user_id (None | str | Unset):
    """

    decision_id: str
    execution_attempt_id: str
    event_kind: str
    occurred_utc: datetime.datetime
    id: str
    tenant_id: str
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    active: bool
    actual_provider: None | str | Unset = UNSET
    actual_model: None | str | Unset = UNSET
    reporting_source: None | str | Unset = UNSET
    failure_classification: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        decision_id = self.decision_id

        execution_attempt_id = self.execution_attempt_id

        event_kind = self.event_kind

        occurred_utc = utc_text(self.occurred_utc)

        id = self.id

        tenant_id = self.tenant_id

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        active = self.active

        actual_provider: None | str | Unset
        if isinstance(self.actual_provider, Unset):
            actual_provider = UNSET
        else:
            actual_provider = self.actual_provider

        actual_model: None | str | Unset
        if isinstance(self.actual_model, Unset):
            actual_model = UNSET
        else:
            actual_model = self.actual_model

        reporting_source: None | str | Unset
        if isinstance(self.reporting_source, Unset):
            reporting_source = UNSET
        else:
            reporting_source = self.reporting_source

        failure_classification: None | str | Unset
        if isinstance(self.failure_classification, Unset):
            failure_classification = UNSET
        else:
            failure_classification = self.failure_classification

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "DecisionId": decision_id,
                "ExecutionAttemptId": execution_attempt_id,
                "EventKind": event_kind,
                "OccurredUtc": occurred_utc,
                "Id": id,
                "TenantId": tenant_id,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
                "Active": active,
            }
        )
        if actual_provider is not UNSET:
            field_dict["ActualProvider"] = actual_provider
        if actual_model is not UNSET:
            field_dict["ActualModel"] = actual_model
        if reporting_source is not UNSET:
            field_dict["ReportingSource"] = reporting_source
        if failure_classification is not UNSET:
            field_dict["FailureClassification"] = failure_classification
        if user_id is not UNSET:
            field_dict["UserId"] = user_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        decision_id = d.pop("DecisionId")

        execution_attempt_id = d.pop("ExecutionAttemptId")

        event_kind = d.pop("EventKind")

        occurred_utc = datetime.datetime.fromisoformat(d.pop("OccurredUtc"))

        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        active = d.pop("Active")

        def _parse_actual_provider(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        actual_provider = _parse_actual_provider(d.pop("ActualProvider", UNSET))

        def _parse_actual_model(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        actual_model = _parse_actual_model(d.pop("ActualModel", UNSET))

        def _parse_reporting_source(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reporting_source = _parse_reporting_source(d.pop("ReportingSource", UNSET))

        def _parse_failure_classification(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        failure_classification = _parse_failure_classification(d.pop("FailureClassification", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        captain_selection_execution_event = cls(
            decision_id=decision_id,
            execution_attempt_id=execution_attempt_id,
            event_kind=event_kind,
            occurred_utc=occurred_utc,
            id=id,
            tenant_id=tenant_id,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            active=active,
            actual_provider=actual_provider,
            actual_model=actual_model,
            reporting_source=reporting_source,
            failure_classification=failure_classification,
            user_id=user_id,
        )

        captain_selection_execution_event.additional_properties = d
        return captain_selection_execution_event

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
