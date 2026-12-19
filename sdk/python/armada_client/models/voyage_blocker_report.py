from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.voyage_blocker_reason_enum import VoyageBlockerReasonEnum
from ..models.voyage_status_enum import VoyageStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.voyage_blocker import VoyageBlocker
    from ..models.voyage_blocker_report_summary_params_type_0 import VoyageBlockerReportSummaryParamsType0


T = TypeVar("T", bound="VoyageBlockerReport")

_WIRE_NAMES = camel_names(
    "VoyageId",
    "VoyageStatus",
    "Finished",
    "Summary",
    "RunningMissions",
    "Blockers",
    "BlockerCount",
    "ComputedUtc",
    "SummaryKey",
    "SummaryParams",
    "MainReason",
)


@_attrs_define
class VoyageBlockerReport:
    """
    Attributes:
        voyage_id (str):
        voyage_status (VoyageStatusEnum):
        finished (bool):
        summary (str):
        running_missions (int):
        blockers (list[VoyageBlocker]):
        blocker_count (int):
        computed_utc (datetime.datetime):
        summary_key (None | str | Unset):
        summary_params (None | Unset | VoyageBlockerReportSummaryParamsType0):
        main_reason (None | Unset | VoyageBlockerReasonEnum):
    """

    voyage_id: str
    voyage_status: VoyageStatusEnum
    finished: bool
    summary: str
    running_missions: int
    blockers: list[VoyageBlocker]
    blocker_count: int
    computed_utc: datetime.datetime
    summary_key: None | str | Unset = UNSET
    summary_params: None | Unset | VoyageBlockerReportSummaryParamsType0 = UNSET
    main_reason: None | Unset | VoyageBlockerReasonEnum = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.voyage_blocker_report_summary_params_type_0 import VoyageBlockerReportSummaryParamsType0  # noqa: PLC0415

        voyage_id = self.voyage_id

        voyage_status = self.voyage_status.value

        finished = self.finished

        summary = self.summary

        running_missions = self.running_missions

        blockers = []
        for blockers_item_data in self.blockers:
            blockers_item = blockers_item_data.to_dict()
            blockers.append(blockers_item)

        blocker_count = self.blocker_count

        computed_utc = utc_text(self.computed_utc)

        summary_key: None | str | Unset
        if isinstance(self.summary_key, Unset):
            summary_key = UNSET
        else:
            summary_key = self.summary_key

        summary_params: dict[str, Any] | None | Unset
        if isinstance(self.summary_params, Unset):
            summary_params = UNSET
        elif isinstance(self.summary_params, VoyageBlockerReportSummaryParamsType0):
            summary_params = self.summary_params.to_dict()
        else:
            summary_params = self.summary_params

        main_reason: None | str | Unset
        if isinstance(self.main_reason, Unset):
            main_reason = UNSET
        elif isinstance(self.main_reason, VoyageBlockerReasonEnum):
            main_reason = self.main_reason.value
        else:
            main_reason = self.main_reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "VoyageId": voyage_id,
                "VoyageStatus": voyage_status,
                "Finished": finished,
                "Summary": summary,
                "RunningMissions": running_missions,
                "Blockers": blockers,
                "BlockerCount": blocker_count,
                "ComputedUtc": computed_utc,
            }
        )
        if summary_key is not UNSET:
            field_dict["SummaryKey"] = summary_key
        if summary_params is not UNSET:
            field_dict["SummaryParams"] = summary_params
        if main_reason is not UNSET:
            field_dict["MainReason"] = main_reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.voyage_blocker import VoyageBlocker  # noqa: PLC0415
        from ..models.voyage_blocker_report_summary_params_type_0 import VoyageBlockerReportSummaryParamsType0  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        voyage_id = d.pop("VoyageId")

        voyage_status = VoyageStatusEnum(d.pop("VoyageStatus"))

        finished = d.pop("Finished")

        summary = d.pop("Summary")

        running_missions = d.pop("RunningMissions")

        blockers = []
        _blockers = d.pop("Blockers")
        for blockers_item_data in _blockers:
            blockers_item = VoyageBlocker.from_dict(blockers_item_data)

            blockers.append(blockers_item)

        blocker_count = d.pop("BlockerCount")

        computed_utc = datetime.datetime.fromisoformat(d.pop("ComputedUtc"))

        def _parse_summary_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        summary_key = _parse_summary_key(d.pop("SummaryKey", UNSET))

        def _parse_summary_params(data: object) -> None | Unset | VoyageBlockerReportSummaryParamsType0:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                summary_params_type_0 = VoyageBlockerReportSummaryParamsType0.from_dict(data)

                return summary_params_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | VoyageBlockerReportSummaryParamsType0, data)

        summary_params = _parse_summary_params(d.pop("SummaryParams", UNSET))

        def _parse_main_reason(data: object) -> None | Unset | VoyageBlockerReasonEnum:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                main_reason_type_0 = VoyageBlockerReasonEnum(data)

                return main_reason_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | VoyageBlockerReasonEnum, data)

        main_reason = _parse_main_reason(d.pop("MainReason", UNSET))

        voyage_blocker_report = cls(
            voyage_id=voyage_id,
            voyage_status=voyage_status,
            finished=finished,
            summary=summary,
            running_missions=running_missions,
            blockers=blockers,
            blocker_count=blocker_count,
            computed_utc=computed_utc,
            summary_key=summary_key,
            summary_params=summary_params,
            main_reason=main_reason,
        )

        voyage_blocker_report.additional_properties = d
        return voyage_blocker_report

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
