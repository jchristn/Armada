from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="PropagationOpenRequest")

_WIRE_NAMES = camel_names(
    "ReleaseId",
    "Packages",
)


@_attrs_define
class PropagationOpenRequest:
    """
    Attributes:
        release_id (None | str | Unset):
        packages (list[str] | Unset):
    """

    release_id: None | str | Unset = UNSET
    packages: list[str] | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        release_id: None | str | Unset
        if isinstance(self.release_id, Unset):
            release_id = UNSET
        else:
            release_id = self.release_id

        packages: list[str] | Unset = UNSET
        if not isinstance(self.packages, Unset):
            packages = self.packages

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if release_id is not UNSET:
            field_dict["ReleaseId"] = release_id
        if packages is not UNSET:
            field_dict["Packages"] = packages

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_release_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        release_id = _parse_release_id(d.pop("ReleaseId", UNSET))

        packages = cast(list[str], d.pop("Packages", UNSET))

        propagation_open_request = cls(
            release_id=release_id,
            packages=packages,
        )

        propagation_open_request.additional_properties = d
        return propagation_open_request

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
