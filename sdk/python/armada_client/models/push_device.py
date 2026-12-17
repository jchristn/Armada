from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.push_category_enum import PushCategoryEnum
from ..models.push_platform_enum import PushPlatformEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="PushDevice")

_WIRE_NAMES = camel_names(
    "Id",
    "Platform",
    "ExpoPushToken",
    "Categories",
    "Active",
    "CreatedUtc",
    "LastSeenUtc",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
    "DeviceName",
    "AppVersion",
    "Locale",
)


@_attrs_define
class PushDevice:
    """
    Attributes:
        id (str):
        platform (PushPlatformEnum):
        expo_push_token (str):
        categories (list[PushCategoryEnum]):
        active (bool):
        created_utc (datetime.datetime):
        last_seen_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        device_name (None | str | Unset):
        app_version (None | str | Unset):
        locale (None | str | Unset):
    """

    id: str
    platform: PushPlatformEnum
    expo_push_token: str
    categories: list[PushCategoryEnum]
    active: bool
    created_utc: datetime.datetime
    last_seen_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    device_name: None | str | Unset = UNSET
    app_version: None | str | Unset = UNSET
    locale: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        platform = self.platform.value

        expo_push_token = self.expo_push_token

        categories = []
        for categories_item_data in self.categories:
            categories_item = categories_item_data.value
            categories.append(categories_item)

        active = self.active

        created_utc = utc_text(self.created_utc)

        last_seen_utc = utc_text(self.last_seen_utc)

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

        device_name: None | str | Unset
        if isinstance(self.device_name, Unset):
            device_name = UNSET
        else:
            device_name = self.device_name

        app_version: None | str | Unset
        if isinstance(self.app_version, Unset):
            app_version = UNSET
        else:
            app_version = self.app_version

        locale: None | str | Unset
        if isinstance(self.locale, Unset):
            locale = UNSET
        else:
            locale = self.locale

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Platform": platform,
                "ExpoPushToken": expo_push_token,
                "Categories": categories,
                "Active": active,
                "CreatedUtc": created_utc,
                "LastSeenUtc": last_seen_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if device_name is not UNSET:
            field_dict["DeviceName"] = device_name
        if app_version is not UNSET:
            field_dict["AppVersion"] = app_version
        if locale is not UNSET:
            field_dict["Locale"] = locale

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        platform = PushPlatformEnum(d.pop("Platform"))

        expo_push_token = d.pop("ExpoPushToken")

        categories = []
        _categories = d.pop("Categories")
        for categories_item_data in _categories:
            categories_item = PushCategoryEnum(categories_item_data)

            categories.append(categories_item)

        active = d.pop("Active")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_seen_utc = datetime.datetime.fromisoformat(d.pop("LastSeenUtc"))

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

        def _parse_device_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        device_name = _parse_device_name(d.pop("DeviceName", UNSET))

        def _parse_app_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        app_version = _parse_app_version(d.pop("AppVersion", UNSET))

        def _parse_locale(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        locale = _parse_locale(d.pop("Locale", UNSET))

        push_device = cls(
            id=id,
            platform=platform,
            expo_push_token=expo_push_token,
            categories=categories,
            active=active,
            created_utc=created_utc,
            last_seen_utc=last_seen_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            device_name=device_name,
            app_version=app_version,
            locale=locale,
        )

        push_device.additional_properties = d
        return push_device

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
