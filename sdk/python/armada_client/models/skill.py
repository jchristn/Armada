from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.scope_enum import ScopeEnum
from ..models.skill_reach_enum import SkillReachEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="Skill")

_WIRE_NAMES = camel_names(
    "Id",
    "Scope",
    "Name",
    "Content",
    "IsBuiltIn",
    "Active",
    "Reach",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
    "Description",
    "Category",
    "ReachEmployeeId",
    "CreatedByEmployeeId",
)


@_attrs_define
class Skill:
    """
    Attributes:
        id (str):
        scope (ScopeEnum):
        name (str):
        content (str):
        is_built_in (bool):
        active (bool):
        reach (SkillReachEnum):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        description (None | str | Unset):
        category (None | str | Unset):
        reach_employee_id (None | str | Unset):
        created_by_employee_id (None | str | Unset):
    """

    id: str
    scope: ScopeEnum
    name: str
    content: str
    is_built_in: bool
    active: bool
    reach: SkillReachEnum
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    category: None | str | Unset = UNSET
    reach_employee_id: None | str | Unset = UNSET
    created_by_employee_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        scope = self.scope.value

        name = self.name

        content = self.content

        is_built_in = self.is_built_in

        active = self.active

        reach = self.reach.value

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        category: None | str | Unset
        if isinstance(self.category, Unset):
            category = UNSET
        else:
            category = self.category

        reach_employee_id: None | str | Unset
        if isinstance(self.reach_employee_id, Unset):
            reach_employee_id = UNSET
        else:
            reach_employee_id = self.reach_employee_id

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
                "Scope": scope,
                "Name": name,
                "Content": content,
                "IsBuiltIn": is_built_in,
                "Active": active,
                "Reach": reach,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if description is not UNSET:
            field_dict["Description"] = description
        if category is not UNSET:
            field_dict["Category"] = category
        if reach_employee_id is not UNSET:
            field_dict["ReachEmployeeId"] = reach_employee_id
        if created_by_employee_id is not UNSET:
            field_dict["CreatedByEmployeeId"] = created_by_employee_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        scope = ScopeEnum(d.pop("Scope"))

        name = d.pop("Name")

        content = d.pop("Content")

        is_built_in = d.pop("IsBuiltIn")

        active = d.pop("Active")

        reach = SkillReachEnum(d.pop("Reach"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_category(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        category = _parse_category(d.pop("Category", UNSET))

        def _parse_reach_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reach_employee_id = _parse_reach_employee_id(d.pop("ReachEmployeeId", UNSET))

        def _parse_created_by_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        created_by_employee_id = _parse_created_by_employee_id(d.pop("CreatedByEmployeeId", UNSET))

        skill = cls(
            id=id,
            scope=scope,
            name=name,
            content=content,
            is_built_in=is_built_in,
            active=active,
            reach=reach,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            description=description,
            category=category,
            reach_employee_id=reach_employee_id,
            created_by_employee_id=created_by_employee_id,
        )

        skill.additional_properties = d
        return skill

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
