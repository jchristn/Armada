from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.upgrade_harbor import UpgradeHarbor
    from ..models.upgrade_report import UpgradeReport


T = TypeVar("T", bound="UpgradeReportPage")

_WIRE_NAMES = camel_names(
    "Show",
    "Restricted",
    "Harbors",
    "Report",
)


@_attrs_define
class UpgradeReportPage:
    """
    Attributes:
        show (bool):
        restricted (bool):
        harbors (list[UpgradeHarbor]):
        report (None | Unset | UpgradeReport):
    """

    show: bool
    restricted: bool
    harbors: list[UpgradeHarbor]
    report: None | Unset | UpgradeReport = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.upgrade_report import UpgradeReport  # noqa: PLC0415

        show = self.show

        restricted = self.restricted

        harbors = []
        for harbors_item_data in self.harbors:
            harbors_item = harbors_item_data.to_dict()
            harbors.append(harbors_item)

        report: dict[str, Any] | None | Unset
        if isinstance(self.report, Unset):
            report = UNSET
        elif isinstance(self.report, UpgradeReport):
            report = self.report.to_dict()
        else:
            report = self.report

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Show": show,
                "Restricted": restricted,
                "Harbors": harbors,
            }
        )
        if report is not UNSET:
            field_dict["Report"] = report

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.upgrade_harbor import UpgradeHarbor  # noqa: PLC0415
        from ..models.upgrade_report import UpgradeReport  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        show = d.pop("Show")

        restricted = d.pop("Restricted")

        harbors = []
        _harbors = d.pop("Harbors")
        for harbors_item_data in _harbors:
            harbors_item = UpgradeHarbor.from_dict(harbors_item_data)

            harbors.append(harbors_item)

        def _parse_report(data: object) -> None | Unset | UpgradeReport:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                report_type_0 = UpgradeReport.from_dict(data)

                return report_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | UpgradeReport, data)

        report = _parse_report(d.pop("Report", UNSET))

        upgrade_report_page = cls(
            show=show,
            restricted=restricted,
            harbors=harbors,
            report=report,
        )

        upgrade_report_page.additional_properties = d
        return upgrade_report_page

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
