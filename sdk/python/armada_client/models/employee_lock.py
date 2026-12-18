from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="EmployeeLock")

_WIRE_NAMES = camel_names(
    "EmployeeId",
    "Field",
    "CreatedUtc",
    "TenantId",
    "LockedByUserId",
    "Reason",
)


@_attrs_define
class EmployeeLock:
    """
    Attributes:
        employee_id (str):
        field (str):
        created_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        locked_by_user_id (None | str | Unset):
        reason (None | str | Unset):
    """

    employee_id: str
    field: str
    created_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    locked_by_user_id: None | str | Unset = UNSET
    reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_id = self.employee_id

        field = self.field

        created_utc = utc_text(self.created_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        locked_by_user_id: None | str | Unset
        if isinstance(self.locked_by_user_id, Unset):
            locked_by_user_id = UNSET
        else:
            locked_by_user_id = self.locked_by_user_id

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeId": employee_id,
                "Field": field,
                "CreatedUtc": created_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if locked_by_user_id is not UNSET:
            field_dict["LockedByUserId"] = locked_by_user_id
        if reason is not UNSET:
            field_dict["Reason"] = reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_id = d.pop("EmployeeId")

        field = d.pop("Field")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_locked_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        locked_by_user_id = _parse_locked_by_user_id(d.pop("LockedByUserId", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        employee_lock = cls(
            employee_id=employee_id,
            field=field,
            created_utc=created_utc,
            tenant_id=tenant_id,
            locked_by_user_id=locked_by_user_id,
            reason=reason,
        )

        employee_lock.additional_properties = d
        return employee_lock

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
