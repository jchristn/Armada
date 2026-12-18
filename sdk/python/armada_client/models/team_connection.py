from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="TeamConnection")

_WIRE_NAMES = camel_names(
    "Id",
    "FirstEmployeeId",
    "SecondEmployeeId",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "FirstEmployeeName",
    "SecondEmployeeName",
    "Reason",
    "CreatedByUserId",
    "CreatedByEmployeeId",
)


@_attrs_define
class TeamConnection:
    """
    Attributes:
        id (str):
        first_employee_id (str):
        second_employee_id (str):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        first_employee_name (None | str | Unset):
        second_employee_name (None | str | Unset):
        reason (None | str | Unset):
        created_by_user_id (None | str | Unset):
        created_by_employee_id (None | str | Unset):
    """

    id: str
    first_employee_id: str
    second_employee_id: str
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    first_employee_name: None | str | Unset = UNSET
    second_employee_name: None | str | Unset = UNSET
    reason: None | str | Unset = UNSET
    created_by_user_id: None | str | Unset = UNSET
    created_by_employee_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        first_employee_id = self.first_employee_id

        second_employee_id = self.second_employee_id

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        first_employee_name: None | str | Unset
        if isinstance(self.first_employee_name, Unset):
            first_employee_name = UNSET
        else:
            first_employee_name = self.first_employee_name

        second_employee_name: None | str | Unset
        if isinstance(self.second_employee_name, Unset):
            second_employee_name = UNSET
        else:
            second_employee_name = self.second_employee_name

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        created_by_user_id: None | str | Unset
        if isinstance(self.created_by_user_id, Unset):
            created_by_user_id = UNSET
        else:
            created_by_user_id = self.created_by_user_id

        created_by_employee_id: None | str | Unset
        if isinstance(self.created_by_employee_id, Unset):
            created_by_employee_id = UNSET
        else:
            created_by_employee_id = self.created_by_employee_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "FirstEmployeeId": first_employee_id,
                "SecondEmployeeId": second_employee_id,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if first_employee_name is not UNSET:
            field_dict["FirstEmployeeName"] = first_employee_name
        if second_employee_name is not UNSET:
            field_dict["SecondEmployeeName"] = second_employee_name
        if reason is not UNSET:
            field_dict["Reason"] = reason
        if created_by_user_id is not UNSET:
            field_dict["CreatedByUserId"] = created_by_user_id
        if created_by_employee_id is not UNSET:
            field_dict["CreatedByEmployeeId"] = created_by_employee_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        first_employee_id = d.pop("FirstEmployeeId")

        second_employee_id = d.pop("SecondEmployeeId")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_first_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        first_employee_name = _parse_first_employee_name(d.pop("FirstEmployeeName", UNSET))

        def _parse_second_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        second_employee_name = _parse_second_employee_name(d.pop("SecondEmployeeName", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        def _parse_created_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        created_by_user_id = _parse_created_by_user_id(d.pop("CreatedByUserId", UNSET))

        def _parse_created_by_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        created_by_employee_id = _parse_created_by_employee_id(d.pop("CreatedByEmployeeId", UNSET))

        team_connection = cls(
            id=id,
            first_employee_id=first_employee_id,
            second_employee_id=second_employee_id,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            first_employee_name=first_employee_name,
            second_employee_name=second_employee_name,
            reason=reason,
            created_by_user_id=created_by_user_id,
            created_by_employee_id=created_by_employee_id,
        )

        team_connection.additional_properties = d
        return team_connection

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
