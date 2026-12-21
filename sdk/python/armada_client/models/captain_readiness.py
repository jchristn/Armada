from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.turn_readiness_enum import TurnReadinessEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="CaptainReadiness")

_WIRE_NAMES = camel_names(
    "CaptainId",
    "CaptainName",
    "State",
    "UntilUtc",
)


@_attrs_define
class CaptainReadiness:
    """
    Attributes:
        captain_id (str):
        captain_name (str):
        state (TurnReadinessEnum):
        until_utc (datetime.datetime | None | Unset):
    """

    captain_id: str
    captain_name: str
    state: TurnReadinessEnum
    until_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        captain_id = self.captain_id

        captain_name = self.captain_name

        state = self.state.value

        until_utc: None | str | Unset
        if isinstance(self.until_utc, Unset):
            until_utc = UNSET
        elif isinstance(self.until_utc, datetime.datetime):
            until_utc = utc_text(self.until_utc)
        else:
            until_utc = self.until_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "CaptainId": captain_id,
                "CaptainName": captain_name,
                "State": state,
            }
        )
        if until_utc is not UNSET:
            field_dict["UntilUtc"] = until_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        captain_id = d.pop("CaptainId")

        captain_name = d.pop("CaptainName")

        state = TurnReadinessEnum(d.pop("State"))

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

        captain_readiness = cls(
            captain_id=captain_id,
            captain_name=captain_name,
            state=state,
            until_utc=until_utc,
        )

        captain_readiness.additional_properties = d
        return captain_readiness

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
