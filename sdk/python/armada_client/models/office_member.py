from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="OfficeMember")

_WIRE_NAMES = camel_names(
    "EmployeeId",
    "UserId",
    "TenantId",
    "CanApprove",
    "CreatedUtc",
    "AddedByUserId",
)


@_attrs_define
class OfficeMember:
    """
    Attributes:
        employee_id (str):
        user_id (str):
        tenant_id (str):
        can_approve (bool):
        created_utc (datetime.datetime):
        added_by_user_id (None | str | Unset):
    """

    employee_id: str
    user_id: str
    tenant_id: str
    can_approve: bool
    created_utc: datetime.datetime
    added_by_user_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_id = self.employee_id

        user_id = self.user_id

        tenant_id = self.tenant_id

        can_approve = self.can_approve

        created_utc = utc_text(self.created_utc)

        added_by_user_id: None | str | Unset
        if isinstance(self.added_by_user_id, Unset):
            added_by_user_id = UNSET
        else:
            added_by_user_id = self.added_by_user_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeId": employee_id,
                "UserId": user_id,
                "TenantId": tenant_id,
                "CanApprove": can_approve,
                "CreatedUtc": created_utc,
            }
        )
        if added_by_user_id is not UNSET:
            field_dict["AddedByUserId"] = added_by_user_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_id = d.pop("EmployeeId")

        user_id = d.pop("UserId")

        tenant_id = d.pop("TenantId")

        can_approve = d.pop("CanApprove")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_added_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        added_by_user_id = _parse_added_by_user_id(d.pop("AddedByUserId", UNSET))

        office_member = cls(
            employee_id=employee_id,
            user_id=user_id,
            tenant_id=tenant_id,
            can_approve=can_approve,
            created_utc=created_utc,
            added_by_user_id=added_by_user_id,
        )

        office_member.additional_properties = d
        return office_member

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
