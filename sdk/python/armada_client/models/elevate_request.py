from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ElevateRequest")

_WIRE_NAMES = camel_names(
    "Password",
    "ElevationSecret",
)


@_attrs_define
class ElevateRequest:
    """
    Attributes:
        password (None | str | Unset):
        elevation_secret (None | str | Unset):
    """

    password: None | str | Unset = UNSET
    elevation_secret: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        password: None | str | Unset
        if isinstance(self.password, Unset):
            password = UNSET
        else:
            password = self.password

        elevation_secret: None | str | Unset
        if isinstance(self.elevation_secret, Unset):
            elevation_secret = UNSET
        else:
            elevation_secret = self.elevation_secret

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if password is not UNSET:
            field_dict["Password"] = password
        if elevation_secret is not UNSET:
            field_dict["ElevationSecret"] = elevation_secret

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_password(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        password = _parse_password(d.pop("Password", UNSET))

        def _parse_elevation_secret(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        elevation_secret = _parse_elevation_secret(d.pop("ElevationSecret", UNSET))

        elevate_request = cls(
            password=password,
            elevation_secret=elevation_secret,
        )

        elevate_request.additional_properties = d
        return elevate_request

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
