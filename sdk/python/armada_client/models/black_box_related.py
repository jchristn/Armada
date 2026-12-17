from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.black_box_nearby_success import BlackBoxNearbySuccess
    from ..models.black_box_similar_entry import BlackBoxSimilarEntry


T = TypeVar("T", bound="BlackBoxRelated")

_WIRE_NAMES = camel_names(
    "SimilarEntries",
    "OccurrencesLast30Days",
    "ArmadaVersions",
    "DownstreamMissionIds",
    "NearbySuccesses",
    "NearbySuccessTotal",
    "Fingerprint",
    "CascadeRootEntryId",
)


@_attrs_define
class BlackBoxRelated:
    """
    Attributes:
        similar_entries (list[BlackBoxSimilarEntry]):
        occurrences_last_30_days (int):
        armada_versions (list[str]):
        downstream_mission_ids (list[str]):
        nearby_successes (list[BlackBoxNearbySuccess]):
        nearby_success_total (int):
        fingerprint (None | str | Unset):
        cascade_root_entry_id (None | str | Unset):
    """

    similar_entries: list[BlackBoxSimilarEntry]
    occurrences_last_30_days: int
    armada_versions: list[str]
    downstream_mission_ids: list[str]
    nearby_successes: list[BlackBoxNearbySuccess]
    nearby_success_total: int
    fingerprint: None | str | Unset = UNSET
    cascade_root_entry_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        similar_entries = []
        for similar_entries_item_data in self.similar_entries:
            similar_entries_item = similar_entries_item_data.to_dict()
            similar_entries.append(similar_entries_item)

        occurrences_last_30_days = self.occurrences_last_30_days

        armada_versions = self.armada_versions

        downstream_mission_ids = self.downstream_mission_ids

        nearby_successes = []
        for nearby_successes_item_data in self.nearby_successes:
            nearby_successes_item = nearby_successes_item_data.to_dict()
            nearby_successes.append(nearby_successes_item)

        nearby_success_total = self.nearby_success_total

        fingerprint: None | str | Unset
        if isinstance(self.fingerprint, Unset):
            fingerprint = UNSET
        else:
            fingerprint = self.fingerprint

        cascade_root_entry_id: None | str | Unset
        if isinstance(self.cascade_root_entry_id, Unset):
            cascade_root_entry_id = UNSET
        else:
            cascade_root_entry_id = self.cascade_root_entry_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "SimilarEntries": similar_entries,
                "OccurrencesLast30Days": occurrences_last_30_days,
                "ArmadaVersions": armada_versions,
                "DownstreamMissionIds": downstream_mission_ids,
                "NearbySuccesses": nearby_successes,
                "NearbySuccessTotal": nearby_success_total,
            }
        )
        if fingerprint is not UNSET:
            field_dict["Fingerprint"] = fingerprint
        if cascade_root_entry_id is not UNSET:
            field_dict["CascadeRootEntryId"] = cascade_root_entry_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_nearby_success import BlackBoxNearbySuccess  # noqa: PLC0415
        from ..models.black_box_similar_entry import BlackBoxSimilarEntry  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        similar_entries = []
        _similar_entries = d.pop("SimilarEntries")
        for similar_entries_item_data in _similar_entries:
            similar_entries_item = BlackBoxSimilarEntry.from_dict(similar_entries_item_data)

            similar_entries.append(similar_entries_item)

        occurrences_last_30_days = d.pop("OccurrencesLast30Days")

        armada_versions = cast(list[str], d.pop("ArmadaVersions"))

        downstream_mission_ids = cast(list[str], d.pop("DownstreamMissionIds"))

        nearby_successes = []
        _nearby_successes = d.pop("NearbySuccesses")
        for nearby_successes_item_data in _nearby_successes:
            nearby_successes_item = BlackBoxNearbySuccess.from_dict(nearby_successes_item_data)

            nearby_successes.append(nearby_successes_item)

        nearby_success_total = d.pop("NearbySuccessTotal")

        def _parse_fingerprint(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        fingerprint = _parse_fingerprint(d.pop("Fingerprint", UNSET))

        def _parse_cascade_root_entry_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        cascade_root_entry_id = _parse_cascade_root_entry_id(d.pop("CascadeRootEntryId", UNSET))

        black_box_related = cls(
            similar_entries=similar_entries,
            occurrences_last_30_days=occurrences_last_30_days,
            armada_versions=armada_versions,
            downstream_mission_ids=downstream_mission_ids,
            nearby_successes=nearby_successes,
            nearby_success_total=nearby_success_total,
            fingerprint=fingerprint,
            cascade_root_entry_id=cascade_root_entry_id,
        )

        black_box_related.additional_properties = d
        return black_box_related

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
