from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.authority_grant_request import AuthorityGrantRequest
    from ..models.authority_item import AuthorityItem


T = TypeVar("T", bound="HireAuthorityLine")

_WIRE_NAMES = camel_names(
    "Asked",
    "Cut",
    "Granted",
    "Why",
)


@_attrs_define
class HireAuthorityLine:
    """
    Attributes:
        asked (AuthorityGrantRequest):
        cut (bool):
        granted (AuthorityItem | None | Unset):
        why (None | str | Unset):
    """

    asked: AuthorityGrantRequest
    cut: bool
    granted: AuthorityItem | None | Unset = UNSET
    why: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.authority_item import AuthorityItem  # noqa: PLC0415

        asked = self.asked.to_dict()

        cut = self.cut

        granted: dict[str, Any] | None | Unset
        if isinstance(self.granted, Unset):
            granted = UNSET
        elif isinstance(self.granted, AuthorityItem):
            granted = self.granted.to_dict()
        else:
            granted = self.granted

        why: None | str | Unset
        if isinstance(self.why, Unset):
            why = UNSET
        else:
            why = self.why

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Asked": asked,
                "Cut": cut,
            }
        )
        if granted is not UNSET:
            field_dict["Granted"] = granted
        if why is not UNSET:
            field_dict["Why"] = why

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.authority_grant_request import AuthorityGrantRequest  # noqa: PLC0415
        from ..models.authority_item import AuthorityItem  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        asked = AuthorityGrantRequest.from_dict(d.pop("Asked"))

        cut = d.pop("Cut")

        def _parse_granted(data: object) -> AuthorityItem | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                granted_type_0 = AuthorityItem.from_dict(data)

                return granted_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(AuthorityItem | None | Unset, data)

        granted = _parse_granted(d.pop("Granted", UNSET))

        def _parse_why(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        why = _parse_why(d.pop("Why", UNSET))

        hire_authority_line = cls(
            asked=asked,
            cut=cut,
            granted=granted,
            why=why,
        )

        hire_authority_line.additional_properties = d
        return hire_authority_line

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
