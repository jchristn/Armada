from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.black_box_diff_stat import BlackBoxDiffStat
    from ..models.black_box_event_ref import BlackBoxEventRef
    from ..models.black_box_evidence_item import BlackBoxEvidenceItem
    from ..models.stage_check_result import StageCheckResult


T = TypeVar("T", bound="BlackBoxEvidenceIndex")

_WIRE_NAMES = camel_names(
    "Objects",
    "CheckResults",
    "Papercuts",
    "RelevantEvents",
    "DiffStat",
)


@_attrs_define
class BlackBoxEvidenceIndex:
    """
    Attributes:
        objects (list[BlackBoxEvidenceItem]):
        check_results (list[StageCheckResult]):
        papercuts (list[str]):
        relevant_events (list[BlackBoxEventRef]):
        diff_stat (BlackBoxDiffStat | None | Unset):
    """

    objects: list[BlackBoxEvidenceItem]
    check_results: list[StageCheckResult]
    papercuts: list[str]
    relevant_events: list[BlackBoxEventRef]
    diff_stat: BlackBoxDiffStat | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.black_box_diff_stat import BlackBoxDiffStat  # noqa: PLC0415

        objects = []
        for objects_item_data in self.objects:
            objects_item = objects_item_data.to_dict()
            objects.append(objects_item)

        check_results = []
        for check_results_item_data in self.check_results:
            check_results_item = check_results_item_data.to_dict()
            check_results.append(check_results_item)

        papercuts = self.papercuts

        relevant_events = []
        for relevant_events_item_data in self.relevant_events:
            relevant_events_item = relevant_events_item_data.to_dict()
            relevant_events.append(relevant_events_item)

        diff_stat: dict[str, Any] | None | Unset
        if isinstance(self.diff_stat, Unset):
            diff_stat = UNSET
        elif isinstance(self.diff_stat, BlackBoxDiffStat):
            diff_stat = self.diff_stat.to_dict()
        else:
            diff_stat = self.diff_stat

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Objects": objects,
                "CheckResults": check_results,
                "Papercuts": papercuts,
                "RelevantEvents": relevant_events,
            }
        )
        if diff_stat is not UNSET:
            field_dict["DiffStat"] = diff_stat

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_diff_stat import BlackBoxDiffStat  # noqa: PLC0415
        from ..models.black_box_event_ref import BlackBoxEventRef  # noqa: PLC0415
        from ..models.black_box_evidence_item import BlackBoxEvidenceItem  # noqa: PLC0415
        from ..models.stage_check_result import StageCheckResult  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        objects = []
        _objects = d.pop("Objects")
        for objects_item_data in _objects:
            objects_item = BlackBoxEvidenceItem.from_dict(objects_item_data)

            objects.append(objects_item)

        check_results = []
        _check_results = d.pop("CheckResults")
        for check_results_item_data in _check_results:
            check_results_item = StageCheckResult.from_dict(check_results_item_data)

            check_results.append(check_results_item)

        papercuts = cast(list[str], d.pop("Papercuts"))

        relevant_events = []
        _relevant_events = d.pop("RelevantEvents")
        for relevant_events_item_data in _relevant_events:
            relevant_events_item = BlackBoxEventRef.from_dict(relevant_events_item_data)

            relevant_events.append(relevant_events_item)

        def _parse_diff_stat(data: object) -> BlackBoxDiffStat | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                diff_stat_type_0 = BlackBoxDiffStat.from_dict(data)

                return diff_stat_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxDiffStat | None | Unset, data)

        diff_stat = _parse_diff_stat(d.pop("DiffStat", UNSET))

        black_box_evidence_index = cls(
            objects=objects,
            check_results=check_results,
            papercuts=papercuts,
            relevant_events=relevant_events,
            diff_stat=diff_stat,
        )

        black_box_evidence_index.additional_properties = d
        return black_box_evidence_index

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
