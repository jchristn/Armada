from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.push_category_enum import PushCategoryEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="PushSettingsInput")

_WIRE_NAMES = camel_names(
    "Enabled",
    "ExpoAccessToken",
    "ExpoAccessTokenSecret",
    "Categories",
    "MaxPerUserPerMinute",
    "DedupeWindowSeconds",
    "MaxDevicesPerUser",
)


@_attrs_define
class PushSettingsInput:
    """
    Attributes:
        enabled (bool | Unset):
        expo_access_token (None | str | Unset):
        expo_access_token_secret (None | str | Unset):
        categories (list[PushCategoryEnum] | Unset):
        max_per_user_per_minute (int | Unset):
        dedupe_window_seconds (int | Unset):
        max_devices_per_user (int | Unset):
    """

    enabled: bool | Unset = UNSET
    expo_access_token: None | str | Unset = UNSET
    expo_access_token_secret: None | str | Unset = UNSET
    categories: list[PushCategoryEnum] | Unset = UNSET
    max_per_user_per_minute: int | Unset = UNSET
    dedupe_window_seconds: int | Unset = UNSET
    max_devices_per_user: int | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        enabled = self.enabled

        expo_access_token: None | str | Unset
        if isinstance(self.expo_access_token, Unset):
            expo_access_token = UNSET
        else:
            expo_access_token = self.expo_access_token

        expo_access_token_secret: None | str | Unset
        if isinstance(self.expo_access_token_secret, Unset):
            expo_access_token_secret = UNSET
        else:
            expo_access_token_secret = self.expo_access_token_secret

        categories: list[str] | Unset = UNSET
        if not isinstance(self.categories, Unset):
            categories = []
            for categories_item_data in self.categories:
                categories_item = categories_item_data.value
                categories.append(categories_item)

        max_per_user_per_minute = self.max_per_user_per_minute

        dedupe_window_seconds = self.dedupe_window_seconds

        max_devices_per_user = self.max_devices_per_user

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if enabled is not UNSET:
            field_dict["Enabled"] = enabled
        if expo_access_token is not UNSET:
            field_dict["ExpoAccessToken"] = expo_access_token
        if expo_access_token_secret is not UNSET:
            field_dict["ExpoAccessTokenSecret"] = expo_access_token_secret
        if categories is not UNSET:
            field_dict["Categories"] = categories
        if max_per_user_per_minute is not UNSET:
            field_dict["MaxPerUserPerMinute"] = max_per_user_per_minute
        if dedupe_window_seconds is not UNSET:
            field_dict["DedupeWindowSeconds"] = dedupe_window_seconds
        if max_devices_per_user is not UNSET:
            field_dict["MaxDevicesPerUser"] = max_devices_per_user

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        enabled = d.pop("Enabled", UNSET)

        def _parse_expo_access_token(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        expo_access_token = _parse_expo_access_token(d.pop("ExpoAccessToken", UNSET))

        def _parse_expo_access_token_secret(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        expo_access_token_secret = _parse_expo_access_token_secret(d.pop("ExpoAccessTokenSecret", UNSET))

        _categories = d.pop("Categories", UNSET)
        categories: list[PushCategoryEnum] | Unset = UNSET
        if _categories is not UNSET:
            categories = []
            for categories_item_data in _categories:
                categories_item = PushCategoryEnum(categories_item_data)

                categories.append(categories_item)

        max_per_user_per_minute = d.pop("MaxPerUserPerMinute", UNSET)

        dedupe_window_seconds = d.pop("DedupeWindowSeconds", UNSET)

        max_devices_per_user = d.pop("MaxDevicesPerUser", UNSET)

        push_settings_input = cls(
            enabled=enabled,
            expo_access_token=expo_access_token,
            expo_access_token_secret=expo_access_token_secret,
            categories=categories,
            max_per_user_per_minute=max_per_user_per_minute,
            dedupe_window_seconds=dedupe_window_seconds,
            max_devices_per_user=max_devices_per_user,
        )

        push_settings_input.additional_properties = d
        return push_settings_input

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
