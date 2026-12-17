from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="RuntimeLoginHealth")

_WIRE_NAMES = camel_names(
    "Status",
    "Total",
    "SignedOut",
    "Expired",
    "Expiring",
    "Unreachable",
    "Message",
)


@_attrs_define
class RuntimeLoginHealth:
    """
    Attributes:
        status (str):
        total (int):
        signed_out (int):
        expired (int):
        expiring (int):
        unreachable (int):
        message (None | str | Unset):
    """

    status: str
    total: int
    signed_out: int
    expired: int
    expiring: int
    unreachable: int
    message: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        status = self.status

        total = self.total

        signed_out = self.signed_out

        expired = self.expired

        expiring = self.expiring

        unreachable = self.unreachable

        message: None | str | Unset
        if isinstance(self.message, Unset):
            message = UNSET
        else:
            message = self.message

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Status": status,
                "Total": total,
                "SignedOut": signed_out,
                "Expired": expired,
                "Expiring": expiring,
                "Unreachable": unreachable,
            }
        )
        if message is not UNSET:
            field_dict["Message"] = message

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        status = d.pop("Status")

        total = d.pop("Total")

        signed_out = d.pop("SignedOut")

        expired = d.pop("Expired")

        expiring = d.pop("Expiring")

        unreachable = d.pop("Unreachable")

        def _parse_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message = _parse_message(d.pop("Message", UNSET))

        runtime_login_health = cls(
            status=status,
            total=total,
            signed_out=signed_out,
            expired=expired,
            expiring=expiring,
            unreachable=unreachable,
            message=message,
        )

        runtime_login_health.additional_properties = d
        return runtime_login_health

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
