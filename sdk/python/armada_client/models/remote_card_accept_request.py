from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="RemoteCardAcceptRequest")

_WIRE_NAMES = camel_names(
    "PendingCardHash",
)


@_attrs_define
class RemoteCardAcceptRequest:
    """
    Attributes:
        pending_card_hash (None | str | Unset):
    """

    pending_card_hash: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        pending_card_hash: None | str | Unset
        if isinstance(self.pending_card_hash, Unset):
            pending_card_hash = UNSET
        else:
            pending_card_hash = self.pending_card_hash

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if pending_card_hash is not UNSET:
            field_dict["PendingCardHash"] = pending_card_hash

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_pending_card_hash(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        pending_card_hash = _parse_pending_card_hash(d.pop("PendingCardHash", UNSET))

        remote_card_accept_request = cls(
            pending_card_hash=pending_card_hash,
        )

        remote_card_accept_request.additional_properties = d
        return remote_card_accept_request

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
