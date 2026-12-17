from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="UsagePricingAttribution")

_WIRE_NAMES = camel_names(
    "Source",
    "SourceUrl",
    "State",
    "RetrievedUtc",
    "AsOf",
)


@_attrs_define
class UsagePricingAttribution:
    """
    Attributes:
        source (str):
        source_url (str):
        state (str):
        retrieved_utc (datetime.datetime | None | Unset):
        as_of (None | str | Unset):
    """

    source: str
    source_url: str
    state: str
    retrieved_utc: datetime.datetime | None | Unset = UNSET
    as_of: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        source = self.source

        source_url = self.source_url

        state = self.state

        retrieved_utc: None | str | Unset
        if isinstance(self.retrieved_utc, Unset):
            retrieved_utc = UNSET
        elif isinstance(self.retrieved_utc, datetime.datetime):
            retrieved_utc = utc_text(self.retrieved_utc)
        else:
            retrieved_utc = self.retrieved_utc

        as_of: None | str | Unset
        if isinstance(self.as_of, Unset):
            as_of = UNSET
        else:
            as_of = self.as_of

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Source": source,
                "SourceUrl": source_url,
                "State": state,
            }
        )
        if retrieved_utc is not UNSET:
            field_dict["RetrievedUtc"] = retrieved_utc
        if as_of is not UNSET:
            field_dict["AsOf"] = as_of

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        source = d.pop("Source")

        source_url = d.pop("SourceUrl")

        state = d.pop("State")

        def _parse_retrieved_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                retrieved_utc_type_0 = datetime.datetime.fromisoformat(data)

                return retrieved_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        retrieved_utc = _parse_retrieved_utc(d.pop("RetrievedUtc", UNSET))

        def _parse_as_of(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        as_of = _parse_as_of(d.pop("AsOf", UNSET))

        usage_pricing_attribution = cls(
            source=source,
            source_url=source_url,
            state=state,
            retrieved_utc=retrieved_utc,
            as_of=as_of,
        )

        usage_pricing_attribution.additional_properties = d
        return usage_pricing_attribution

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
