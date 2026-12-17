from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.runtime_login_candidate import RuntimeLoginCandidate


T = TypeVar("T", bound="RuntimeLoginDiscoveryResult")

_WIRE_NAMES = camel_names(
    "Candidates",
    "DiscoveredUtc",
    "HarborId",
)


@_attrs_define
class RuntimeLoginDiscoveryResult:
    """
    Attributes:
        candidates (list[RuntimeLoginCandidate]):
        discovered_utc (datetime.datetime):
        harbor_id (None | str | Unset):
    """

    candidates: list[RuntimeLoginCandidate]
    discovered_utc: datetime.datetime
    harbor_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        candidates = []
        for candidates_item_data in self.candidates:
            candidates_item = candidates_item_data.to_dict()
            candidates.append(candidates_item)

        discovered_utc = utc_text(self.discovered_utc)

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Candidates": candidates,
                "DiscoveredUtc": discovered_utc,
            }
        )
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.runtime_login_candidate import RuntimeLoginCandidate  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        candidates = []
        _candidates = d.pop("Candidates")
        for candidates_item_data in _candidates:
            candidates_item = RuntimeLoginCandidate.from_dict(candidates_item_data)

            candidates.append(candidates_item)

        discovered_utc = datetime.datetime.fromisoformat(d.pop("DiscoveredUtc"))

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        runtime_login_discovery_result = cls(
            candidates=candidates,
            discovered_utc=discovered_utc,
            harbor_id=harbor_id,
        )

        runtime_login_discovery_result.additional_properties = d
        return runtime_login_discovery_result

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
