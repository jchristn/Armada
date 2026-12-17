from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.objective import Objective
    from ..models.objective_refinement_session import ObjectiveRefinementSession
    from ..models.objective_refinement_summary_response import ObjectiveRefinementSummaryResponse


T = TypeVar("T", bound="ObjectiveRefinementApplyResponse")

_WIRE_NAMES = camel_names(
    "Summary",
    "Objective",
    "Session",
)


@_attrs_define
class ObjectiveRefinementApplyResponse:
    """
    Attributes:
        summary (ObjectiveRefinementSummaryResponse):
        objective (Objective):
        session (None | ObjectiveRefinementSession | Unset):
    """

    summary: ObjectiveRefinementSummaryResponse
    objective: Objective
    session: None | ObjectiveRefinementSession | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.objective_refinement_session import ObjectiveRefinementSession  # noqa: PLC0415

        summary = self.summary.to_dict()

        objective = self.objective.to_dict()

        session: dict[str, Any] | None | Unset
        if isinstance(self.session, Unset):
            session = UNSET
        elif isinstance(self.session, ObjectiveRefinementSession):
            session = self.session.to_dict()
        else:
            session = self.session

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Summary": summary,
                "Objective": objective,
            }
        )
        if session is not UNSET:
            field_dict["Session"] = session

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.objective import Objective  # noqa: PLC0415
        from ..models.objective_refinement_session import ObjectiveRefinementSession  # noqa: PLC0415
        from ..models.objective_refinement_summary_response import ObjectiveRefinementSummaryResponse  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        summary = ObjectiveRefinementSummaryResponse.from_dict(d.pop("Summary"))

        objective = Objective.from_dict(d.pop("Objective"))

        def _parse_session(data: object) -> None | ObjectiveRefinementSession | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                session_type_0 = ObjectiveRefinementSession.from_dict(data)

                return session_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | ObjectiveRefinementSession | Unset, data)

        session = _parse_session(d.pop("Session", UNSET))

        objective_refinement_apply_response = cls(
            summary=summary,
            objective=objective,
            session=session,
        )

        objective_refinement_apply_response.additional_properties = d
        return objective_refinement_apply_response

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
