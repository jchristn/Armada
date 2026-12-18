from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.message_thread_state_enum import MessageThreadStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="MessageThread")

_WIRE_NAMES = camel_names(
    "Id",
    "Subject",
    "State",
    "MessageCount",
    "CreatedUtc",
    "LastMessageUtc",
    "LastUpdateUtc",
    "TenantId",
    "ClosedReason",
    "CreatedByEmployeeId",
    "CreatedByUserId",
    "LineageId",
)


@_attrs_define
class MessageThread:
    """
    Attributes:
        id (str):
        subject (str):
        state (MessageThreadStateEnum):
        message_count (int):
        created_utc (datetime.datetime):
        last_message_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        closed_reason (None | str | Unset):
        created_by_employee_id (None | str | Unset):
        created_by_user_id (None | str | Unset):
        lineage_id (None | str | Unset):
    """

    id: str
    subject: str
    state: MessageThreadStateEnum
    message_count: int
    created_utc: datetime.datetime
    last_message_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    closed_reason: None | str | Unset = UNSET
    created_by_employee_id: None | str | Unset = UNSET
    created_by_user_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        subject = self.subject

        state = self.state.value

        message_count = self.message_count

        created_utc = utc_text(self.created_utc)

        last_message_utc = utc_text(self.last_message_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        closed_reason: None | str | Unset
        if isinstance(self.closed_reason, Unset):
            closed_reason = UNSET
        else:
            closed_reason = self.closed_reason

        created_by_employee_id: None | str | Unset
        if isinstance(self.created_by_employee_id, Unset):
            created_by_employee_id = UNSET
        else:
            created_by_employee_id = self.created_by_employee_id

        created_by_user_id: None | str | Unset
        if isinstance(self.created_by_user_id, Unset):
            created_by_user_id = UNSET
        else:
            created_by_user_id = self.created_by_user_id

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Subject": subject,
                "State": state,
                "MessageCount": message_count,
                "CreatedUtc": created_utc,
                "LastMessageUtc": last_message_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if closed_reason is not UNSET:
            field_dict["ClosedReason"] = closed_reason
        if created_by_employee_id is not UNSET:
            field_dict["CreatedByEmployeeId"] = created_by_employee_id
        if created_by_user_id is not UNSET:
            field_dict["CreatedByUserId"] = created_by_user_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        subject = d.pop("Subject")

        state = MessageThreadStateEnum(d.pop("State"))

        message_count = d.pop("MessageCount")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_message_utc = datetime.datetime.fromisoformat(d.pop("LastMessageUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_closed_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        closed_reason = _parse_closed_reason(d.pop("ClosedReason", UNSET))

        def _parse_created_by_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        created_by_employee_id = _parse_created_by_employee_id(d.pop("CreatedByEmployeeId", UNSET))

        def _parse_created_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        created_by_user_id = _parse_created_by_user_id(d.pop("CreatedByUserId", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        message_thread = cls(
            id=id,
            subject=subject,
            state=state,
            message_count=message_count,
            created_utc=created_utc,
            last_message_utc=last_message_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            closed_reason=closed_reason,
            created_by_employee_id=created_by_employee_id,
            created_by_user_id=created_by_user_id,
            lineage_id=lineage_id,
        )

        message_thread.additional_properties = d
        return message_thread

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
