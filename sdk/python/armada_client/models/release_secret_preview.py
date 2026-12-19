from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ReleaseSecretPreview")

_WIRE_NAMES = camel_names(
    "RegistryId",
    "Granted",
    "SecretName",
    "Variable",
    "KeyReach",
)


@_attrs_define
class ReleaseSecretPreview:
    """
    Attributes:
        registry_id (str):
        granted (bool):
        secret_name (None | str | Unset):
        variable (None | str | Unset):
        key_reach (None | str | Unset):
    """

    registry_id: str
    granted: bool
    secret_name: None | str | Unset = UNSET
    variable: None | str | Unset = UNSET
    key_reach: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        registry_id = self.registry_id

        granted = self.granted

        secret_name: None | str | Unset
        if isinstance(self.secret_name, Unset):
            secret_name = UNSET
        else:
            secret_name = self.secret_name

        variable: None | str | Unset
        if isinstance(self.variable, Unset):
            variable = UNSET
        else:
            variable = self.variable

        key_reach: None | str | Unset
        if isinstance(self.key_reach, Unset):
            key_reach = UNSET
        else:
            key_reach = self.key_reach

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "RegistryId": registry_id,
                "Granted": granted,
            }
        )
        if secret_name is not UNSET:
            field_dict["SecretName"] = secret_name
        if variable is not UNSET:
            field_dict["Variable"] = variable
        if key_reach is not UNSET:
            field_dict["KeyReach"] = key_reach

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        registry_id = d.pop("RegistryId")

        granted = d.pop("Granted")

        def _parse_secret_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        secret_name = _parse_secret_name(d.pop("SecretName", UNSET))

        def _parse_variable(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        variable = _parse_variable(d.pop("Variable", UNSET))

        def _parse_key_reach(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        key_reach = _parse_key_reach(d.pop("KeyReach", UNSET))

        release_secret_preview = cls(
            registry_id=registry_id,
            granted=granted,
            secret_name=secret_name,
            variable=variable,
            key_reach=key_reach,
        )

        release_secret_preview.additional_properties = d
        return release_secret_preview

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
