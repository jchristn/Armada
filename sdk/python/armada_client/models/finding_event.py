from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.finding_act_enum import FindingActEnum
from ..models.finding_disposition_enum import FindingDispositionEnum
from ..models.finding_state_enum import FindingStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="FindingEvent")

_WIRE_NAMES = camel_names(
    "Id",
    "FindingId",
    "Sequence",
    "Act",
    "State",
    "CreatedUtc",
    "TenantId",
    "Disposition",
    "Text",
    "ActorEmployeeId",
    "ActorUserId",
    "MissionId",
)


@_attrs_define
class FindingEvent:
    """
    Attributes:
        id (str):
        finding_id (str):
        sequence (int):
        act (FindingActEnum):
        state (FindingStateEnum):
        created_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        disposition (FindingDispositionEnum | None | Unset):
        text (None | str | Unset):
        actor_employee_id (None | str | Unset):
        actor_user_id (None | str | Unset):
        mission_id (None | str | Unset):
    """

    id: str
    finding_id: str
    sequence: int
    act: FindingActEnum
    state: FindingStateEnum
    created_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    disposition: FindingDispositionEnum | None | Unset = UNSET
    text: None | str | Unset = UNSET
    actor_employee_id: None | str | Unset = UNSET
    actor_user_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        finding_id = self.finding_id

        sequence = self.sequence

        act = self.act.value

        state = self.state.value

        created_utc = utc_text(self.created_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        disposition: None | str | Unset
        if isinstance(self.disposition, Unset):
            disposition = UNSET
        elif isinstance(self.disposition, FindingDispositionEnum):
            disposition = self.disposition.value
        else:
            disposition = self.disposition

        text: None | str | Unset
        if isinstance(self.text, Unset):
            text = UNSET
        else:
            text = self.text

        actor_employee_id: None | str | Unset
        if isinstance(self.actor_employee_id, Unset):
            actor_employee_id = UNSET
        else:
            actor_employee_id = self.actor_employee_id

        actor_user_id: None | str | Unset
        if isinstance(self.actor_user_id, Unset):
            actor_user_id = UNSET
        else:
            actor_user_id = self.actor_user_id

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "FindingId": finding_id,
                "Sequence": sequence,
                "Act": act,
                "State": state,
                "CreatedUtc": created_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if disposition is not UNSET:
            field_dict["Disposition"] = disposition
        if text is not UNSET:
            field_dict["Text"] = text
        if actor_employee_id is not UNSET:
            field_dict["ActorEmployeeId"] = actor_employee_id
        if actor_user_id is not UNSET:
            field_dict["ActorUserId"] = actor_user_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        finding_id = d.pop("FindingId")

        sequence = d.pop("Sequence")

        act = FindingActEnum(d.pop("Act"))

        state = FindingStateEnum(d.pop("State"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_disposition(data: object) -> FindingDispositionEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                disposition_type_0 = FindingDispositionEnum(data)

                return disposition_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(FindingDispositionEnum | None | Unset, data)

        disposition = _parse_disposition(d.pop("Disposition", UNSET))

        def _parse_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        text = _parse_text(d.pop("Text", UNSET))

        def _parse_actor_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        actor_employee_id = _parse_actor_employee_id(d.pop("ActorEmployeeId", UNSET))

        def _parse_actor_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        actor_user_id = _parse_actor_user_id(d.pop("ActorUserId", UNSET))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        finding_event = cls(
            id=id,
            finding_id=finding_id,
            sequence=sequence,
            act=act,
            state=state,
            created_utc=created_utc,
            tenant_id=tenant_id,
            disposition=disposition,
            text=text,
            actor_employee_id=actor_employee_id,
            actor_user_id=actor_user_id,
            mission_id=mission_id,
        )

        finding_event.additional_properties = d
        return finding_event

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
