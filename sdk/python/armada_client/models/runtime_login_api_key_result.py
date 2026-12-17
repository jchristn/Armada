from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="RuntimeLoginApiKeyResult")

_WIRE_NAMES = camel_names(
    "LoginId",
    "HasApiKey",
    "ApiKeyPreview",
    "ApiKeyUpdatedUtc",
)


@_attrs_define
class RuntimeLoginApiKeyResult:
    """
    Attributes:
        login_id (str):
        has_api_key (bool):
        api_key_preview (None | str | Unset):
        api_key_updated_utc (datetime.datetime | None | Unset):
    """

    login_id: str
    has_api_key: bool
    api_key_preview: None | str | Unset = UNSET
    api_key_updated_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        login_id = self.login_id

        has_api_key = self.has_api_key

        api_key_preview: None | str | Unset
        if isinstance(self.api_key_preview, Unset):
            api_key_preview = UNSET
        else:
            api_key_preview = self.api_key_preview

        api_key_updated_utc: None | str | Unset
        if isinstance(self.api_key_updated_utc, Unset):
            api_key_updated_utc = UNSET
        elif isinstance(self.api_key_updated_utc, datetime.datetime):
            api_key_updated_utc = utc_text(self.api_key_updated_utc)
        else:
            api_key_updated_utc = self.api_key_updated_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "LoginId": login_id,
                "HasApiKey": has_api_key,
            }
        )
        if api_key_preview is not UNSET:
            field_dict["ApiKeyPreview"] = api_key_preview
        if api_key_updated_utc is not UNSET:
            field_dict["ApiKeyUpdatedUtc"] = api_key_updated_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        login_id = d.pop("LoginId")

        has_api_key = d.pop("HasApiKey")

        def _parse_api_key_preview(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        api_key_preview = _parse_api_key_preview(d.pop("ApiKeyPreview", UNSET))

        def _parse_api_key_updated_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                api_key_updated_utc_type_0 = datetime.datetime.fromisoformat(data)

                return api_key_updated_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        api_key_updated_utc = _parse_api_key_updated_utc(d.pop("ApiKeyUpdatedUtc", UNSET))

        runtime_login_api_key_result = cls(
            login_id=login_id,
            has_api_key=has_api_key,
            api_key_preview=api_key_preview,
            api_key_updated_utc=api_key_updated_utc,
        )

        runtime_login_api_key_result.additional_properties = d
        return runtime_login_api_key_result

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
