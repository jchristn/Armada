from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.guard_explanation import GuardExplanation
    from ..models.guard_limit import GuardLimit


T = TypeVar("T", bound="GuardTable")

_WIRE_NAMES = camel_names(
    "Server",
    "Set",
    "StricterOnly",
)


@_attrs_define
class GuardTable:
    """
    Attributes:
        server (list[GuardExplanation]):
        set_ (list[GuardLimit]):
        stricter_only (bool):
    """

    server: list[GuardExplanation]
    set_: list[GuardLimit]
    stricter_only: bool
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        server = []
        for server_item_data in self.server:
            server_item = server_item_data.to_dict()
            server.append(server_item)

        set_ = []
        for set_item_data in self.set_:
            set_item = set_item_data.to_dict()
            set_.append(set_item)

        stricter_only = self.stricter_only

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Server": server,
                "Set": set_,
                "StricterOnly": stricter_only,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.guard_explanation import GuardExplanation  # noqa: PLC0415
        from ..models.guard_limit import GuardLimit  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        server = []
        _server = d.pop("Server")
        for server_item_data in _server:
            server_item = GuardExplanation.from_dict(server_item_data)

            server.append(server_item)

        set_ = []
        _set_ = d.pop("Set")
        for set_item_data in _set_:
            set_item = GuardLimit.from_dict(set_item_data)

            set_.append(set_item)

        stricter_only = d.pop("StricterOnly")

        guard_table = cls(
            server=server,
            set_=set_,
            stricter_only=stricter_only,
        )

        guard_table.additional_properties = d
        return guard_table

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
