from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.a2a_peer import A2APeer


T = TypeVar("T", bound="A2APeerRegistration")

_WIRE_NAMES = camel_names(
    "Peer",
    "Credential",
)


@_attrs_define
class A2APeerRegistration:
    """
    Attributes:
        peer (A2APeer):
        credential (str):
    """

    peer: A2APeer
    credential: str
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        peer = self.peer.to_dict()

        credential = self.credential

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Peer": peer,
                "Credential": credential,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.a2a_peer import A2APeer  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        peer = A2APeer.from_dict(d.pop("Peer"))

        credential = d.pop("Credential")

        a2a_peer_registration = cls(
            peer=peer,
            credential=credential,
        )

        a2a_peer_registration.additional_properties = d
        return a2a_peer_registration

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
