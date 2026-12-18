from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.guard_action_enum import GuardActionEnum
from ..models.guard_enum import GuardEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="GuardEvent")

_WIRE_NAMES = camel_names(
    "Id",
    "Guard",
    "Action",
    "Limit",
    "Used",
    "Detail",
    "CreatedUtc",
    "TenantId",
    "LineageId",
    "RootLineageId",
    "EmployeeId",
    "FreezeId",
)


@_attrs_define
class GuardEvent:
    """
    Attributes:
        id (str):
        guard (GuardEnum):
        action (GuardActionEnum):
        limit (int):
        used (int):
        detail (str):
        created_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        lineage_id (None | str | Unset):
        root_lineage_id (None | str | Unset):
        employee_id (None | str | Unset):
        freeze_id (None | str | Unset):
    """

    id: str
    guard: GuardEnum
    action: GuardActionEnum
    limit: int
    used: int
    detail: str
    created_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    root_lineage_id: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    freeze_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        guard = self.guard.value

        action = self.action.value

        limit = self.limit

        used = self.used

        detail = self.detail

        created_utc = utc_text(self.created_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        root_lineage_id: None | str | Unset
        if isinstance(self.root_lineage_id, Unset):
            root_lineage_id = UNSET
        else:
            root_lineage_id = self.root_lineage_id

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        freeze_id: None | str | Unset
        if isinstance(self.freeze_id, Unset):
            freeze_id = UNSET
        else:
            freeze_id = self.freeze_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Guard": guard,
                "Action": action,
                "Limit": limit,
                "Used": used,
                "Detail": detail,
                "CreatedUtc": created_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if root_lineage_id is not UNSET:
            field_dict["RootLineageId"] = root_lineage_id
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if freeze_id is not UNSET:
            field_dict["FreezeId"] = freeze_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        guard = GuardEnum(d.pop("Guard"))

        action = GuardActionEnum(d.pop("Action"))

        limit = d.pop("Limit")

        used = d.pop("Used")

        detail = d.pop("Detail")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_root_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        root_lineage_id = _parse_root_lineage_id(d.pop("RootLineageId", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_freeze_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        freeze_id = _parse_freeze_id(d.pop("FreezeId", UNSET))

        guard_event = cls(
            id=id,
            guard=guard,
            action=action,
            limit=limit,
            used=used,
            detail=detail,
            created_utc=created_utc,
            tenant_id=tenant_id,
            lineage_id=lineage_id,
            root_lineage_id=root_lineage_id,
            employee_id=employee_id,
            freeze_id=freeze_id,
        )

        guard_event.additional_properties = d
        return guard_event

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
