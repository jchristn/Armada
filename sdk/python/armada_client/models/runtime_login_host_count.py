from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="RuntimeLoginHostCount")

_WIRE_NAMES = camel_names(
    "HostName",
    "Count",
    "SignedIn",
    "HarborId",
)


@_attrs_define
class RuntimeLoginHostCount:
    """
    Attributes:
        host_name (str):
        count (int):
        signed_in (int):
        harbor_id (None | str | Unset):
    """

    host_name: str
    count: int
    signed_in: int
    harbor_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        host_name = self.host_name

        count = self.count

        signed_in = self.signed_in

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "HostName": host_name,
                "Count": count,
                "SignedIn": signed_in,
            }
        )
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        host_name = d.pop("HostName")

        count = d.pop("Count")

        signed_in = d.pop("SignedIn")

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        runtime_login_host_count = cls(
            host_name=host_name,
            count=count,
            signed_in=signed_in,
            harbor_id=harbor_id,
        )

        runtime_login_host_count.additional_properties = d
        return runtime_login_host_count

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
