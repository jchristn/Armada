from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.inbox_urgency_enum import InboxUrgencyEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="MessageSendRequest")

_WIRE_NAMES = camel_names(
    "To",
    "MessageThreadId",
    "Subject",
    "Body",
    "Urgency",
)


@_attrs_define
class MessageSendRequest:
    """
    Attributes:
        to (list[str] | None | Unset):
        message_thread_id (None | str | Unset):
        subject (None | str | Unset):
        body (None | str | Unset):
        urgency (InboxUrgencyEnum | Unset):
    """

    to: list[str] | None | Unset = UNSET
    message_thread_id: None | str | Unset = UNSET
    subject: None | str | Unset = UNSET
    body: None | str | Unset = UNSET
    urgency: InboxUrgencyEnum | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        to: list[str] | None | Unset
        if isinstance(self.to, Unset):
            to = UNSET
        elif isinstance(self.to, list):
            to = self.to

        else:
            to = self.to

        message_thread_id: None | str | Unset
        if isinstance(self.message_thread_id, Unset):
            message_thread_id = UNSET
        else:
            message_thread_id = self.message_thread_id

        subject: None | str | Unset
        if isinstance(self.subject, Unset):
            subject = UNSET
        else:
            subject = self.subject

        body: None | str | Unset
        if isinstance(self.body, Unset):
            body = UNSET
        else:
            body = self.body

        urgency: str | Unset = UNSET
        if not isinstance(self.urgency, Unset):
            urgency = self.urgency.value

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if to is not UNSET:
            field_dict["To"] = to
        if message_thread_id is not UNSET:
            field_dict["MessageThreadId"] = message_thread_id
        if subject is not UNSET:
            field_dict["Subject"] = subject
        if body is not UNSET:
            field_dict["Body"] = body
        if urgency is not UNSET:
            field_dict["Urgency"] = urgency

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_to(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                to_type_0 = cast(list[str], data)

                return to_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        to = _parse_to(d.pop("To", UNSET))

        def _parse_message_thread_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message_thread_id = _parse_message_thread_id(d.pop("MessageThreadId", UNSET))

        def _parse_subject(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        subject = _parse_subject(d.pop("Subject", UNSET))

        def _parse_body(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        body = _parse_body(d.pop("Body", UNSET))

        _urgency = d.pop("Urgency", UNSET)
        urgency: InboxUrgencyEnum | Unset
        if isinstance(_urgency, Unset):
            urgency = UNSET
        else:
            urgency = InboxUrgencyEnum(_urgency)

        message_send_request = cls(
            to=to,
            message_thread_id=message_thread_id,
            subject=subject,
            body=body,
            urgency=urgency,
        )

        message_send_request.additional_properties = d
        return message_send_request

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
