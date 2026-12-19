from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.agent_task_event_kind_enum import AgentTaskEventKindEnum
from ..models.agent_task_state_enum import AgentTaskStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="AgentTaskEvent")

_WIRE_NAMES = camel_names(
    "Id",
    "TaskId",
    "Sequence",
    "State",
    "Kind",
    "CreatedUtc",
    "TenantId",
    "Text",
    "TurnId",
    "Payload",
)


@_attrs_define
class AgentTaskEvent:
    """
    Attributes:
        id (str):
        task_id (str):
        sequence (int):
        state (AgentTaskStateEnum):
        kind (AgentTaskEventKindEnum):
        created_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        text (None | str | Unset):
        turn_id (None | str | Unset):
        payload (None | str | Unset):
    """

    id: str
    task_id: str
    sequence: int
    state: AgentTaskStateEnum
    kind: AgentTaskEventKindEnum
    created_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    text: None | str | Unset = UNSET
    turn_id: None | str | Unset = UNSET
    payload: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        task_id = self.task_id

        sequence = self.sequence

        state = self.state.value

        kind = self.kind.value

        created_utc = utc_text(self.created_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        text: None | str | Unset
        if isinstance(self.text, Unset):
            text = UNSET
        else:
            text = self.text

        turn_id: None | str | Unset
        if isinstance(self.turn_id, Unset):
            turn_id = UNSET
        else:
            turn_id = self.turn_id

        payload: None | str | Unset
        if isinstance(self.payload, Unset):
            payload = UNSET
        else:
            payload = self.payload

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TaskId": task_id,
                "Sequence": sequence,
                "State": state,
                "Kind": kind,
                "CreatedUtc": created_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if text is not UNSET:
            field_dict["Text"] = text
        if turn_id is not UNSET:
            field_dict["TurnId"] = turn_id
        if payload is not UNSET:
            field_dict["Payload"] = payload

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        task_id = d.pop("TaskId")

        sequence = d.pop("Sequence")

        state = AgentTaskStateEnum(d.pop("State"))

        kind = AgentTaskEventKindEnum(d.pop("Kind"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        text = _parse_text(d.pop("Text", UNSET))

        def _parse_turn_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        turn_id = _parse_turn_id(d.pop("TurnId", UNSET))

        def _parse_payload(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        payload = _parse_payload(d.pop("Payload", UNSET))

        agent_task_event = cls(
            id=id,
            task_id=task_id,
            sequence=sequence,
            state=state,
            kind=kind,
            created_utc=created_utc,
            tenant_id=tenant_id,
            text=text,
            turn_id=turn_id,
            payload=payload,
        )

        agent_task_event.additional_properties = d
        return agent_task_event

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
