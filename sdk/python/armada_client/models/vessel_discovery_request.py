from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="VesselDiscoveryRequest")

_WIRE_NAMES = camel_names(
    "Directories",
    "Roots",
    "MaxDepth",
    "HarborId",
    "RunInBackground",
)


@_attrs_define
class VesselDiscoveryRequest:
    """
    Attributes:
        directories (list[str] | Unset):
        roots (list[str] | Unset):
        max_depth (int | None | Unset):
        harbor_id (None | str | Unset):
        run_in_background (bool | Unset):
    """

    directories: list[str] | Unset = UNSET
    roots: list[str] | Unset = UNSET
    max_depth: int | None | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    run_in_background: bool | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        directories: list[str] | Unset = UNSET
        if not isinstance(self.directories, Unset):
            directories = self.directories

        roots: list[str] | Unset = UNSET
        if not isinstance(self.roots, Unset):
            roots = self.roots

        max_depth: int | None | Unset
        if isinstance(self.max_depth, Unset):
            max_depth = UNSET
        else:
            max_depth = self.max_depth

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        run_in_background = self.run_in_background

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if directories is not UNSET:
            field_dict["Directories"] = directories
        if roots is not UNSET:
            field_dict["Roots"] = roots
        if max_depth is not UNSET:
            field_dict["MaxDepth"] = max_depth
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if run_in_background is not UNSET:
            field_dict["RunInBackground"] = run_in_background

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        directories = cast(list[str], d.pop("Directories", UNSET))

        roots = cast(list[str], d.pop("Roots", UNSET))

        def _parse_max_depth(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_depth = _parse_max_depth(d.pop("MaxDepth", UNSET))

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        run_in_background = d.pop("RunInBackground", UNSET)

        vessel_discovery_request = cls(
            directories=directories,
            roots=roots,
            max_depth=max_depth,
            harbor_id=harbor_id,
            run_in_background=run_in_background,
        )

        vessel_discovery_request.additional_properties = d
        return vessel_discovery_request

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
