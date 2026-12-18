from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="AgentMessageRecipient")

_WIRE_NAMES = camel_names(
    "Id",
    "MessageId",
    "EmployeeId",
    "UserId",
    "Name",
    "InboxItemId",
    "DeliveredUtc",
)


@_attrs_define
class AgentMessageRecipient:
    """
    Attributes:
        id (str):
        message_id (str):
        employee_id (None | str | Unset):
        user_id (None | str | Unset):
        name (None | str | Unset):
        inbox_item_id (None | str | Unset):
        delivered_utc (datetime.datetime | None | Unset):
    """

    id: str
    message_id: str
    employee_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    name: None | str | Unset = UNSET
    inbox_item_id: None | str | Unset = UNSET
    delivered_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        message_id = self.message_id

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        name: None | str | Unset
        if isinstance(self.name, Unset):
            name = UNSET
        else:
            name = self.name

        inbox_item_id: None | str | Unset
        if isinstance(self.inbox_item_id, Unset):
            inbox_item_id = UNSET
        else:
            inbox_item_id = self.inbox_item_id

        delivered_utc: None | str | Unset
        if isinstance(self.delivered_utc, Unset):
            delivered_utc = UNSET
        elif isinstance(self.delivered_utc, datetime.datetime):
            delivered_utc = utc_text(self.delivered_utc)
        else:
            delivered_utc = self.delivered_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "MessageId": message_id,
            }
        )
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if name is not UNSET:
            field_dict["Name"] = name
        if inbox_item_id is not UNSET:
            field_dict["InboxItemId"] = inbox_item_id
        if delivered_utc is not UNSET:
            field_dict["DeliveredUtc"] = delivered_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        message_id = d.pop("MessageId")

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        name = _parse_name(d.pop("Name", UNSET))

        def _parse_inbox_item_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        inbox_item_id = _parse_inbox_item_id(d.pop("InboxItemId", UNSET))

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

        agent_message_recipient = cls(
            id=id,
            message_id=message_id,
            employee_id=employee_id,
            user_id=user_id,
            name=name,
            inbox_item_id=inbox_item_id,
            delivered_utc=delivered_utc,
        )

        agent_message_recipient.additional_properties = d
        return agent_message_recipient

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
