from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.runtime_login_launch_settings_api_key_variables import RuntimeLoginLaunchSettingsApiKeyVariables


T = TypeVar("T", bound="RuntimeLoginLaunchSettings")

_WIRE_NAMES = camel_names(
    "InheritedCredentialVariables",
    "ApiKeyFileName",
    "MaxApiKeyFileBytes",
    "ApiKeyVariables",
    "GeminiForceFileStorage",
)


@_attrs_define
class RuntimeLoginLaunchSettings:
    """
    Attributes:
        inherited_credential_variables (list[str]):
        api_key_file_name (str):
        max_api_key_file_bytes (int):
        api_key_variables (RuntimeLoginLaunchSettingsApiKeyVariables):
        gemini_force_file_storage (bool):
    """

    inherited_credential_variables: list[str]
    api_key_file_name: str
    max_api_key_file_bytes: int
    api_key_variables: RuntimeLoginLaunchSettingsApiKeyVariables
    gemini_force_file_storage: bool
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        inherited_credential_variables = self.inherited_credential_variables

        api_key_file_name = self.api_key_file_name

        max_api_key_file_bytes = self.max_api_key_file_bytes

        api_key_variables = self.api_key_variables.to_dict()

        gemini_force_file_storage = self.gemini_force_file_storage

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "InheritedCredentialVariables": inherited_credential_variables,
                "ApiKeyFileName": api_key_file_name,
                "MaxApiKeyFileBytes": max_api_key_file_bytes,
                "ApiKeyVariables": api_key_variables,
                "GeminiForceFileStorage": gemini_force_file_storage,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.runtime_login_launch_settings_api_key_variables import RuntimeLoginLaunchSettingsApiKeyVariables  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        inherited_credential_variables = cast(list[str], d.pop("InheritedCredentialVariables"))

        api_key_file_name = d.pop("ApiKeyFileName")

        max_api_key_file_bytes = d.pop("MaxApiKeyFileBytes")

        api_key_variables = RuntimeLoginLaunchSettingsApiKeyVariables.from_dict(d.pop("ApiKeyVariables"))

        gemini_force_file_storage = d.pop("GeminiForceFileStorage")

        runtime_login_launch_settings = cls(
            inherited_credential_variables=inherited_credential_variables,
            api_key_file_name=api_key_file_name,
            max_api_key_file_bytes=max_api_key_file_bytes,
            api_key_variables=api_key_variables,
            gemini_force_file_storage=gemini_force_file_storage,
        )

        runtime_login_launch_settings.additional_properties = d
        return runtime_login_launch_settings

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
