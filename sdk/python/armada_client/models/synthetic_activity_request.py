from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="SyntheticActivityRequest")

_WIRE_NAMES = camel_names(
    "BatchId",
    "Days",
    "Density",
    "Entropy",
    "Seed",
    "ToUtc",
)


@_attrs_define
class SyntheticActivityRequest:
    """
    Attributes:
        batch_id (str | Unset):
        days (int | Unset):
        density (float | Unset):
        entropy (float | Unset):
        seed (int | Unset):
        to_utc (datetime.datetime | Unset):
    """

    batch_id: str | Unset = UNSET
    days: int | Unset = UNSET
    density: float | Unset = UNSET
    entropy: float | Unset = UNSET
    seed: int | Unset = UNSET
    to_utc: datetime.datetime | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        batch_id = self.batch_id

        days = self.days

        density = self.density

        entropy = self.entropy

        seed = self.seed

        to_utc: str | Unset = UNSET
        if not isinstance(self.to_utc, Unset):
            to_utc = utc_text(self.to_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if batch_id is not UNSET:
            field_dict["BatchId"] = batch_id
        if days is not UNSET:
            field_dict["Days"] = days
        if density is not UNSET:
            field_dict["Density"] = density
        if entropy is not UNSET:
            field_dict["Entropy"] = entropy
        if seed is not UNSET:
            field_dict["Seed"] = seed
        if to_utc is not UNSET:
            field_dict["ToUtc"] = to_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        batch_id = d.pop("BatchId", UNSET)

        days = d.pop("Days", UNSET)

        density = d.pop("Density", UNSET)

        entropy = d.pop("Entropy", UNSET)

        seed = d.pop("Seed", UNSET)

        _to_utc = d.pop("ToUtc", UNSET)
        to_utc: datetime.datetime | Unset
        if isinstance(_to_utc, Unset):
            to_utc = UNSET
        else:
            to_utc = datetime.datetime.fromisoformat(_to_utc)

        synthetic_activity_request = cls(
            batch_id=batch_id,
            days=days,
            density=density,
            entropy=entropy,
            seed=seed,
            to_utc=to_utc,
        )

        synthetic_activity_request.additional_properties = d
        return synthetic_activity_request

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
