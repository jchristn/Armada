from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.lendable_approval_enum import LendableApprovalEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="InboxOption")

_WIRE_NAMES = camel_names(
    "Name",
    "PersonOnly",
    "NeedsElevation",
    "NeedsConfirmation",
    "LendableKind",
    "SeenArgument",
)


@_attrs_define
class InboxOption:
    """
    Attributes:
        name (str):
        person_only (bool):
        needs_elevation (bool):
        needs_confirmation (bool):
        lendable_kind (LendableApprovalEnum | None | Unset):
        seen_argument (None | str | Unset):
    """

    name: str
    person_only: bool
    needs_elevation: bool
    needs_confirmation: bool
    lendable_kind: LendableApprovalEnum | None | Unset = UNSET
    seen_argument: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name = self.name

        person_only = self.person_only

        needs_elevation = self.needs_elevation

        needs_confirmation = self.needs_confirmation

        lendable_kind: None | str | Unset
        if isinstance(self.lendable_kind, Unset):
            lendable_kind = UNSET
        elif isinstance(self.lendable_kind, LendableApprovalEnum):
            lendable_kind = self.lendable_kind.value
        else:
            lendable_kind = self.lendable_kind

        seen_argument: None | str | Unset
        if isinstance(self.seen_argument, Unset):
            seen_argument = UNSET
        else:
            seen_argument = self.seen_argument

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Name": name,
                "PersonOnly": person_only,
                "NeedsElevation": needs_elevation,
                "NeedsConfirmation": needs_confirmation,
            }
        )
        if lendable_kind is not UNSET:
            field_dict["LendableKind"] = lendable_kind
        if seen_argument is not UNSET:
            field_dict["SeenArgument"] = seen_argument

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        name = d.pop("Name")

        person_only = d.pop("PersonOnly")

        needs_elevation = d.pop("NeedsElevation")

        needs_confirmation = d.pop("NeedsConfirmation")

        def _parse_lendable_kind(data: object) -> LendableApprovalEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                lendable_kind_type_0 = LendableApprovalEnum(data)

                return lendable_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(LendableApprovalEnum | None | Unset, data)

        lendable_kind = _parse_lendable_kind(d.pop("LendableKind", UNSET))

        def _parse_seen_argument(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        seen_argument = _parse_seen_argument(d.pop("SeenArgument", UNSET))

        inbox_option = cls(
            name=name,
            person_only=person_only,
            needs_elevation=needs_elevation,
            needs_confirmation=needs_confirmation,
            lendable_kind=lendable_kind,
            seen_argument=seen_argument,
        )

        inbox_option.additional_properties = d
        return inbox_option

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
