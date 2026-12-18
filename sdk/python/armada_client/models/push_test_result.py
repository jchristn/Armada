from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.push_error_code_enum import PushErrorCodeEnum
from ..models.push_test_status_enum import PushTestStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="PushTestResult")

_WIRE_NAMES = camel_names(
    "DeviceId",
    "Status",
    "TicketId",
    "Error",
    "Message",
    "MessageKey",
)


@_attrs_define
class PushTestResult:
    """
    Attributes:
        device_id (str):
        status (PushTestStatusEnum):
        ticket_id (None | str | Unset):
        error (None | PushErrorCodeEnum | Unset):
        message (None | str | Unset):
        message_key (None | str | Unset):
    """

    device_id: str
    status: PushTestStatusEnum
    ticket_id: None | str | Unset = UNSET
    error: None | PushErrorCodeEnum | Unset = UNSET
    message: None | str | Unset = UNSET
    message_key: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        device_id = self.device_id

        status = self.status.value

        ticket_id: None | str | Unset
        if isinstance(self.ticket_id, Unset):
            ticket_id = UNSET
        else:
            ticket_id = self.ticket_id

        error: None | str | Unset
        if isinstance(self.error, Unset):
            error = UNSET
        elif isinstance(self.error, PushErrorCodeEnum):
            error = self.error.value
        else:
            error = self.error

        message: None | str | Unset
        if isinstance(self.message, Unset):
            message = UNSET
        else:
            message = self.message

        message_key: None | str | Unset
        if isinstance(self.message_key, Unset):
            message_key = UNSET
        else:
            message_key = self.message_key

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "DeviceId": device_id,
                "Status": status,
            }
        )
        if ticket_id is not UNSET:
            field_dict["TicketId"] = ticket_id
        if error is not UNSET:
            field_dict["Error"] = error
        if message is not UNSET:
            field_dict["Message"] = message
        if message_key is not UNSET:
            field_dict["MessageKey"] = message_key

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        device_id = d.pop("DeviceId")

        status = PushTestStatusEnum(d.pop("Status"))

        def _parse_ticket_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        ticket_id = _parse_ticket_id(d.pop("TicketId", UNSET))

        def _parse_error(data: object) -> None | PushErrorCodeEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                error_type_0 = PushErrorCodeEnum(data)

                return error_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | PushErrorCodeEnum | Unset, data)

        error = _parse_error(d.pop("Error", UNSET))

        def _parse_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message = _parse_message(d.pop("Message", UNSET))

        def _parse_message_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message_key = _parse_message_key(d.pop("MessageKey", UNSET))

        push_test_result = cls(
            device_id=device_id,
            status=status,
            ticket_id=ticket_id,
            error=error,
            message=message,
            message_key=message_key,
        )

        push_test_result.additional_properties = d
        return push_test_result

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
