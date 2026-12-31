from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.brief_lint_result import BriefLintResult
    from ..models.mission_overlap_warning import MissionOverlapWarning
    from ..models.routing_advice import RoutingAdvice


T = TypeVar("T", bound="MissionOverlapPreview")

_WIRE_NAMES = camel_names(
    "VesselId",
    "SerializeOverlappingMissions",
    "LikelyFiles",
    "LikelyFileCount",
    "ScopedFileCount",
    "BriefPathCount",
    "TrackedFilesKnown",
    "Warnings",
    "WarningCount",
    "ActiveMissionsCompared",
    "ActiveMissionsTruncated",
    "SuggestedDependsOnMissionId",
    "BriefLint",
    "RoutingAdvice",
)


@_attrs_define
class MissionOverlapPreview:
    """
    Attributes:
        vessel_id (str):
        serialize_overlapping_missions (bool):
        likely_files (list[str]):
        likely_file_count (int):
        scoped_file_count (int):
        brief_path_count (int):
        tracked_files_known (bool):
        warnings (list[MissionOverlapWarning]):
        warning_count (int):
        active_missions_compared (int):
        active_missions_truncated (bool):
        suggested_depends_on_mission_id (None | str | Unset):
        brief_lint (BriefLintResult | None | Unset):
        routing_advice (None | RoutingAdvice | Unset):
    """

    vessel_id: str
    serialize_overlapping_missions: bool
    likely_files: list[str]
    likely_file_count: int
    scoped_file_count: int
    brief_path_count: int
    tracked_files_known: bool
    warnings: list[MissionOverlapWarning]
    warning_count: int
    active_missions_compared: int
    active_missions_truncated: bool
    suggested_depends_on_mission_id: None | str | Unset = UNSET
    brief_lint: BriefLintResult | None | Unset = UNSET
    routing_advice: None | RoutingAdvice | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.brief_lint_result import BriefLintResult  # noqa: PLC0415
        from ..models.routing_advice import RoutingAdvice  # noqa: PLC0415

        vessel_id = self.vessel_id

        serialize_overlapping_missions = self.serialize_overlapping_missions

        likely_files = self.likely_files

        likely_file_count = self.likely_file_count

        scoped_file_count = self.scoped_file_count

        brief_path_count = self.brief_path_count

        tracked_files_known = self.tracked_files_known

        warnings = []
        for warnings_item_data in self.warnings:
            warnings_item = warnings_item_data.to_dict()
            warnings.append(warnings_item)

        warning_count = self.warning_count

        active_missions_compared = self.active_missions_compared

        active_missions_truncated = self.active_missions_truncated

        suggested_depends_on_mission_id: None | str | Unset
        if isinstance(self.suggested_depends_on_mission_id, Unset):
            suggested_depends_on_mission_id = UNSET
        else:
            suggested_depends_on_mission_id = self.suggested_depends_on_mission_id

        brief_lint: dict[str, Any] | None | Unset
        if isinstance(self.brief_lint, Unset):
            brief_lint = UNSET
        elif isinstance(self.brief_lint, BriefLintResult):
            brief_lint = self.brief_lint.to_dict()
        else:
            brief_lint = self.brief_lint

        routing_advice: dict[str, Any] | None | Unset
        if isinstance(self.routing_advice, Unset):
            routing_advice = UNSET
        elif isinstance(self.routing_advice, RoutingAdvice):
            routing_advice = self.routing_advice.to_dict()
        else:
            routing_advice = self.routing_advice

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "VesselId": vessel_id,
                "SerializeOverlappingMissions": serialize_overlapping_missions,
                "LikelyFiles": likely_files,
                "LikelyFileCount": likely_file_count,
                "ScopedFileCount": scoped_file_count,
                "BriefPathCount": brief_path_count,
                "TrackedFilesKnown": tracked_files_known,
                "Warnings": warnings,
                "WarningCount": warning_count,
                "ActiveMissionsCompared": active_missions_compared,
                "ActiveMissionsTruncated": active_missions_truncated,
            }
        )
        if suggested_depends_on_mission_id is not UNSET:
            field_dict["SuggestedDependsOnMissionId"] = suggested_depends_on_mission_id
        if brief_lint is not UNSET:
            field_dict["BriefLint"] = brief_lint
        if routing_advice is not UNSET:
            field_dict["RoutingAdvice"] = routing_advice

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.brief_lint_result import BriefLintResult  # noqa: PLC0415
        from ..models.mission_overlap_warning import MissionOverlapWarning  # noqa: PLC0415
        from ..models.routing_advice import RoutingAdvice  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        vessel_id = d.pop("VesselId")

        serialize_overlapping_missions = d.pop("SerializeOverlappingMissions")

        likely_files = cast(list[str], d.pop("LikelyFiles"))

        likely_file_count = d.pop("LikelyFileCount")

        scoped_file_count = d.pop("ScopedFileCount")

        brief_path_count = d.pop("BriefPathCount")

        tracked_files_known = d.pop("TrackedFilesKnown")

        warnings = []
        _warnings = d.pop("Warnings")
        for warnings_item_data in _warnings:
            warnings_item = MissionOverlapWarning.from_dict(warnings_item_data)

            warnings.append(warnings_item)

        warning_count = d.pop("WarningCount")

        active_missions_compared = d.pop("ActiveMissionsCompared")

        active_missions_truncated = d.pop("ActiveMissionsTruncated")

        def _parse_suggested_depends_on_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        suggested_depends_on_mission_id = _parse_suggested_depends_on_mission_id(
            d.pop("SuggestedDependsOnMissionId", UNSET)
        )

        def _parse_brief_lint(data: object) -> BriefLintResult | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                brief_lint_type_0 = BriefLintResult.from_dict(data)

                return brief_lint_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BriefLintResult | None | Unset, data)

        brief_lint = _parse_brief_lint(d.pop("BriefLint", UNSET))

        def _parse_routing_advice(data: object) -> None | RoutingAdvice | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                routing_advice_type_0 = RoutingAdvice.from_dict(data)

                return routing_advice_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RoutingAdvice | Unset, data)

        routing_advice = _parse_routing_advice(d.pop("RoutingAdvice", UNSET))

        mission_overlap_preview = cls(
            vessel_id=vessel_id,
            serialize_overlapping_missions=serialize_overlapping_missions,
            likely_files=likely_files,
            likely_file_count=likely_file_count,
            scoped_file_count=scoped_file_count,
            brief_path_count=brief_path_count,
            tracked_files_known=tracked_files_known,
            warnings=warnings,
            warning_count=warning_count,
            active_missions_compared=active_missions_compared,
            active_missions_truncated=active_missions_truncated,
            suggested_depends_on_mission_id=suggested_depends_on_mission_id,
            brief_lint=brief_lint,
            routing_advice=routing_advice,
        )

        mission_overlap_preview.additional_properties = d
        return mission_overlap_preview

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
