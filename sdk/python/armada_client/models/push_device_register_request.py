from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.push_category_enum import PushCategoryEnum
from ..models.push_platform_enum import PushPlatformEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="PushDeviceRegisterRequest")

_WIRE_NAMES = camel_names(
    "Platform",
    "ExpoPushToken",
    "DeviceName",
    "AppVersion",
    "Locale",
    "Categories",
)


@_attrs_define
class PushDeviceRegisterRequest:
    """
    Attributes:
        platform (None | PushPlatformEnum | Unset):
        expo_push_token (None | str | Unset):
        device_name (None | str | Unset):
        app_version (None | str | Unset):
        locale (None | str | Unset):
        categories (list[PushCategoryEnum] | None | Unset):
    """

    platform: None | PushPlatformEnum | Unset = UNSET
    expo_push_token: None | str | Unset = UNSET
    device_name: None | str | Unset = UNSET
    app_version: None | str | Unset = UNSET
    locale: None | str | Unset = UNSET
    categories: list[PushCategoryEnum] | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        platform: None | str | Unset
        if isinstance(self.platform, Unset):
            platform = UNSET
        elif isinstance(self.platform, PushPlatformEnum):
            platform = self.platform.value
        else:
            platform = self.platform

        expo_push_token: None | str | Unset
        if isinstance(self.expo_push_token, Unset):
            expo_push_token = UNSET
        else:
            expo_push_token = self.expo_push_token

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

        categories: list[str] | None | Unset
        if isinstance(self.categories, Unset):
            categories = UNSET
        elif isinstance(self.categories, list):
            categories = []
            for categories_type_0_item_data in self.categories:
                categories_type_0_item = categories_type_0_item_data.value
                categories.append(categories_type_0_item)

        else:
            categories = self.categories

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if platform is not UNSET:
            field_dict["Platform"] = platform
        if expo_push_token is not UNSET:
            field_dict["ExpoPushToken"] = expo_push_token
        if device_name is not UNSET:
            field_dict["DeviceName"] = device_name
        if app_version is not UNSET:
            field_dict["AppVersion"] = app_version
        if locale is not UNSET:
            field_dict["Locale"] = locale
        if categories is not UNSET:
            field_dict["Categories"] = categories

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_platform(data: object) -> None | PushPlatformEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                platform_type_0 = PushPlatformEnum(data)

                return platform_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | PushPlatformEnum | Unset, data)

        platform = _parse_platform(d.pop("Platform", UNSET))

        def _parse_expo_push_token(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        expo_push_token = _parse_expo_push_token(d.pop("ExpoPushToken", UNSET))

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

        def _parse_categories(data: object) -> list[PushCategoryEnum] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                categories_type_0 = []
                _categories_type_0 = data
                for categories_type_0_item_data in _categories_type_0:
                    categories_type_0_item = PushCategoryEnum(categories_type_0_item_data)

                    categories_type_0.append(categories_type_0_item)

                return categories_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[PushCategoryEnum] | None | Unset, data)

        categories = _parse_categories(d.pop("Categories", UNSET))

        push_device_register_request = cls(
            platform=platform,
            expo_push_token=expo_push_token,
            device_name=device_name,
            app_version=app_version,
            locale=locale,
            categories=categories,
        )

        push_device_register_request.additional_properties = d
        return push_device_register_request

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
