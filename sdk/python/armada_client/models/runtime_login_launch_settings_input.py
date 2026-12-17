from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.runtime_login_launch_settings_input_api_key_variables import (
        RuntimeLoginLaunchSettingsInputApiKeyVariables,
    )


T = TypeVar("T", bound="RuntimeLoginLaunchSettingsInput")

_WIRE_NAMES = camel_names(
    "InheritedCredentialVariables",
    "ApiKeyFileName",
    "MaxApiKeyFileBytes",
    "ApiKeyVariables",
    "GeminiForceFileStorage",
)


@_attrs_define
class RuntimeLoginLaunchSettingsInput:
    """
    Attributes:
        inherited_credential_variables (list[str] | Unset):
        api_key_file_name (str | Unset):
        max_api_key_file_bytes (int | Unset):
        api_key_variables (RuntimeLoginLaunchSettingsInputApiKeyVariables | Unset):
        gemini_force_file_storage (bool | Unset):
    """

    inherited_credential_variables: list[str] | Unset = UNSET
    api_key_file_name: str | Unset = UNSET
    max_api_key_file_bytes: int | Unset = UNSET
    api_key_variables: RuntimeLoginLaunchSettingsInputApiKeyVariables | Unset = UNSET
    gemini_force_file_storage: bool | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        inherited_credential_variables: list[str] | Unset = UNSET
        if not isinstance(self.inherited_credential_variables, Unset):
            inherited_credential_variables = self.inherited_credential_variables

        api_key_file_name = self.api_key_file_name

        max_api_key_file_bytes = self.max_api_key_file_bytes

        api_key_variables: dict[str, Any] | Unset = UNSET
        if not isinstance(self.api_key_variables, Unset):
            api_key_variables = self.api_key_variables.to_dict()

        gemini_force_file_storage = self.gemini_force_file_storage

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if inherited_credential_variables is not UNSET:
            field_dict["InheritedCredentialVariables"] = inherited_credential_variables
        if api_key_file_name is not UNSET:
            field_dict["ApiKeyFileName"] = api_key_file_name
        if max_api_key_file_bytes is not UNSET:
            field_dict["MaxApiKeyFileBytes"] = max_api_key_file_bytes
        if api_key_variables is not UNSET:
            field_dict["ApiKeyVariables"] = api_key_variables
        if gemini_force_file_storage is not UNSET:
            field_dict["GeminiForceFileStorage"] = gemini_force_file_storage

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.runtime_login_launch_settings_input_api_key_variables import (
            RuntimeLoginLaunchSettingsInputApiKeyVariables,  # noqa: PLC0415
        )

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        inherited_credential_variables = cast(list[str], d.pop("InheritedCredentialVariables", UNSET))

        api_key_file_name = d.pop("ApiKeyFileName", UNSET)

        max_api_key_file_bytes = d.pop("MaxApiKeyFileBytes", UNSET)

        _api_key_variables = d.pop("ApiKeyVariables", UNSET)
        api_key_variables: RuntimeLoginLaunchSettingsInputApiKeyVariables | Unset
        if isinstance(_api_key_variables, Unset):
            api_key_variables = UNSET
        else:
            api_key_variables = RuntimeLoginLaunchSettingsInputApiKeyVariables.from_dict(_api_key_variables)

        gemini_force_file_storage = d.pop("GeminiForceFileStorage", UNSET)

        runtime_login_launch_settings_input = cls(
            inherited_credential_variables=inherited_credential_variables,
            api_key_file_name=api_key_file_name,
            max_api_key_file_bytes=max_api_key_file_bytes,
            api_key_variables=api_key_variables,
            gemini_force_file_storage=gemini_force_file_storage,
        )

        runtime_login_launch_settings_input.additional_properties = d
        return runtime_login_launch_settings_input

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
