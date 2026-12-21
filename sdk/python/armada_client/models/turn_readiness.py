from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.turn_readiness_enum import TurnReadinessEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.captain_readiness import CaptainReadiness


T = TypeVar("T", bound="TurnReadiness")

_WIRE_NAMES = camel_names(
    "State",
    "CanChange",
    "People",
    "CaptainName",
    "UntilUtc",
    "Captains",
)


@_attrs_define
class TurnReadiness:
    """
    Attributes:
        state (TurnReadinessEnum):
        can_change (bool):
        people (list[str]):
        captain_name (None | str | Unset):
        until_utc (datetime.datetime | None | Unset):
        captains (list[CaptainReadiness] | None | Unset):
    """

    state: TurnReadinessEnum
    can_change: bool
    people: list[str]
    captain_name: None | str | Unset = UNSET
    until_utc: datetime.datetime | None | Unset = UNSET
    captains: list[CaptainReadiness] | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        state = self.state.value

        can_change = self.can_change

        people = self.people

        captain_name: None | str | Unset
        if isinstance(self.captain_name, Unset):
            captain_name = UNSET
        else:
            captain_name = self.captain_name

        until_utc: None | str | Unset
        if isinstance(self.until_utc, Unset):
            until_utc = UNSET
        elif isinstance(self.until_utc, datetime.datetime):
            until_utc = utc_text(self.until_utc)
        else:
            until_utc = self.until_utc

        captains: list[dict[str, Any]] | None | Unset
        if isinstance(self.captains, Unset):
            captains = UNSET
        elif isinstance(self.captains, list):
            captains = []
            for captains_type_0_item_data in self.captains:
                captains_type_0_item = captains_type_0_item_data.to_dict()
                captains.append(captains_type_0_item)

        else:
            captains = self.captains

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "State": state,
                "CanChange": can_change,
                "People": people,
            }
        )
        if captain_name is not UNSET:
            field_dict["CaptainName"] = captain_name
        if until_utc is not UNSET:
            field_dict["UntilUtc"] = until_utc
        if captains is not UNSET:
            field_dict["Captains"] = captains

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.captain_readiness import CaptainReadiness  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        state = TurnReadinessEnum(d.pop("State"))

        can_change = d.pop("CanChange")

        people = cast(list[str], d.pop("People"))

        def _parse_captain_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_name = _parse_captain_name(d.pop("CaptainName", UNSET))

        def _parse_until_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                until_utc_type_0 = datetime.datetime.fromisoformat(data)

                return until_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        until_utc = _parse_until_utc(d.pop("UntilUtc", UNSET))

        def _parse_captains(data: object) -> list[CaptainReadiness] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                captains_type_0 = []
                _captains_type_0 = data
                for captains_type_0_item_data in _captains_type_0:
                    captains_type_0_item = CaptainReadiness.from_dict(captains_type_0_item_data)

                    captains_type_0.append(captains_type_0_item)

                return captains_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[CaptainReadiness] | None | Unset, data)

        captains = _parse_captains(d.pop("Captains", UNSET))

        turn_readiness = cls(
            state=state,
            can_change=can_change,
            people=people,
            captain_name=captain_name,
            until_utc=until_utc,
            captains=captains,
        )

        turn_readiness.additional_properties = d
        return turn_readiness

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
