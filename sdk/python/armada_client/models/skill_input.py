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

T = TypeVar("T", bound="SkillInput")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "UserId",
    "Scope",
    "Name",
    "Description",
    "Category",
    "Content",
    "IsBuiltIn",
    "Active",
    "Reach",
    "ReachEmployeeId",
    "CreatedByEmployeeId",
    "CreatedUtc",
    "LastUpdateUtc",
)


@_attrs_define
class SkillInput:
    """
    Attributes:
        id (str | Unset):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        scope (ScopeEnum | Unset):
        name (str | Unset):
        description (None | str | Unset):
        category (None | str | Unset):
        content (str | Unset):
        is_built_in (bool | Unset):
        active (bool | Unset):
        reach (SkillReachEnum | Unset):
        reach_employee_id (None | str | Unset):
        created_by_employee_id (None | str | Unset):
        created_utc (datetime.datetime | Unset):
        last_update_utc (datetime.datetime | Unset):
    """

    id: str | Unset = UNSET
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    scope: ScopeEnum | Unset = UNSET
    name: str | Unset = UNSET
    description: None | str | Unset = UNSET
    category: None | str | Unset = UNSET
    content: str | Unset = UNSET
    is_built_in: bool | Unset = UNSET
    active: bool | Unset = UNSET
    reach: SkillReachEnum | Unset = UNSET
    reach_employee_id: None | str | Unset = UNSET
    created_by_employee_id: None | str | Unset = UNSET
    created_utc: datetime.datetime | Unset = UNSET
    last_update_utc: datetime.datetime | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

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

        scope: str | Unset = UNSET
        if not isinstance(self.scope, Unset):
            scope = self.scope.value

        name = self.name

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

        content = self.content

        is_built_in = self.is_built_in

        active = self.active

        reach: str | Unset = UNSET
        if not isinstance(self.reach, Unset):
            reach = self.reach.value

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

        created_utc: str | Unset = UNSET
        if not isinstance(self.created_utc, Unset):
            created_utc = utc_text(self.created_utc)

        last_update_utc: str | Unset = UNSET
        if not isinstance(self.last_update_utc, Unset):
            last_update_utc = utc_text(self.last_update_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if id is not UNSET:
            field_dict["Id"] = id
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if scope is not UNSET:
            field_dict["Scope"] = scope
        if name is not UNSET:
            field_dict["Name"] = name
        if description is not UNSET:
            field_dict["Description"] = description
        if category is not UNSET:
            field_dict["Category"] = category
        if content is not UNSET:
            field_dict["Content"] = content
        if is_built_in is not UNSET:
            field_dict["IsBuiltIn"] = is_built_in
        if active is not UNSET:
            field_dict["Active"] = active
        if reach is not UNSET:
            field_dict["Reach"] = reach
        if reach_employee_id is not UNSET:
            field_dict["ReachEmployeeId"] = reach_employee_id
        if created_by_employee_id is not UNSET:
            field_dict["CreatedByEmployeeId"] = created_by_employee_id
        if created_utc is not UNSET:
            field_dict["CreatedUtc"] = created_utc
        if last_update_utc is not UNSET:
            field_dict["LastUpdateUtc"] = last_update_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id", UNSET)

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

        _scope = d.pop("Scope", UNSET)
        scope: ScopeEnum | Unset
        if isinstance(_scope, Unset):
            scope = UNSET
        else:
            scope = ScopeEnum(_scope)

        name = d.pop("Name", UNSET)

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

        content = d.pop("Content", UNSET)

        is_built_in = d.pop("IsBuiltIn", UNSET)

        active = d.pop("Active", UNSET)

        _reach = d.pop("Reach", UNSET)
        reach: SkillReachEnum | Unset
        if isinstance(_reach, Unset):
            reach = UNSET
        else:
            reach = SkillReachEnum(_reach)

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

        _created_utc = d.pop("CreatedUtc", UNSET)
        created_utc: datetime.datetime | Unset
        if isinstance(_created_utc, Unset):
            created_utc = UNSET
        else:
            created_utc = datetime.datetime.fromisoformat(_created_utc)

        _last_update_utc = d.pop("LastUpdateUtc", UNSET)
        last_update_utc: datetime.datetime | Unset
        if isinstance(_last_update_utc, Unset):
            last_update_utc = UNSET
        else:
            last_update_utc = datetime.datetime.fromisoformat(_last_update_utc)

        skill_input = cls(
            id=id,
            tenant_id=tenant_id,
            user_id=user_id,
            scope=scope,
            name=name,
            description=description,
            category=category,
            content=content,
            is_built_in=is_built_in,
            active=active,
            reach=reach,
            reach_employee_id=reach_employee_id,
            created_by_employee_id=created_by_employee_id,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
        )

        skill_input.additional_properties = d
        return skill_input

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
